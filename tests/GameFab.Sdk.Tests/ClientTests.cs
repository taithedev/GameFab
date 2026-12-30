using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GameFab;
using GameFab.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using NUnit.Framework;

public sealed class ClientTests
{
    private const string Title =
        "{\"data\":{\"titleId\":\"AB12CD34\",\"name\":\"2026-01-02T03:04:05Z\",\"environment\":\"staging\"," +
        "\"time\":\"2026-12-29T23:04:07.123Z\",\"addedLater\":1},\"requestId\":\"req-1\"}";

    /// <summary>Gives the prepared answers in order and records what was asked.</summary>
    private sealed class Script : IGameFabTransport
    {
        private readonly Queue<Func<GameFabHttpResponse>> answers = new Queue<Func<GameFabHttpResponse>>();
        public readonly List<GameFabHttpRequest> Requests = new List<GameFabHttpRequest>();

        public Script Answer(int status, string body, string retryAfter = null)
        {
            answers.Enqueue(() => new GameFabHttpResponse { Status = status, Body = body, RetryAfter = retryAfter });
            return this;
        }

        public Script Fail(bool timedOut)
        {
            answers.Enqueue(() => throw new GameFabTransportException("no route", timedOut));
            return this;
        }

        public Task<GameFabHttpResponse> SendAsync(GameFabHttpRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request);
            return Task.FromResult(answers.Dequeue()());
        }
    }

    private readonly List<TimeSpan> waits = new List<TimeSpan>();
    private readonly List<string> log = new List<string>();

    [SetUp]
    public void Clear()
    {
        waits.Clear();
        log.Clear();
    }

    private GameFabClient Client(Script script, Action<GameFabOptions> change = null)
    {
        var options = new GameFabOptions
        {
            TitleId = "AB12CD34",
            Environment = "staging",
            ApiAddress = "https://api.example.test/base/",
            Log = log.Add,
        };
        change?.Invoke(options);
        var client = new GameFabClient(options, script, new MemoryStorage());
        client.Caller.Wait = (time, _) =>
        {
            waits.Add(time);
            return Task.CompletedTask;
        };
        return client;
    }

    private static GameFabException Failure(GameFabClient client) =>
        Assert.ThrowsAsync<GameFabException>(() => client.GetTitleInfoAsync());

    private static string Error(string code, string more = "") =>
        "{\"error\":{\"code\":\"" + code + "\",\"message\":\"Said so.\"" + more + "},\"requestId\":\"req-2\"}";

    [Test]
    public async Task Sends_the_title_and_reads_the_answer()
    {
        var script = new Script().Answer(200, Title);
        var title = await Client(script).GetTitleInfoAsync();

        var request = script.Requests.Single();
        Assert.That(request.Address.AbsoluteUri, Is.EqualTo("https://api.example.test/base/v1/Client/GetTitleInfo"));
        Assert.That(request.Headers["X-GameFab-Title"], Is.EqualTo("AB12CD34"));
        Assert.That(request.Headers["X-GameFab-Environment"], Is.EqualTo("staging"));
        Assert.That(request.Body, Is.EqualTo("{}"));
        Assert.That(title.TitleId, Is.EqualTo("AB12CD34"));
        Assert.That(title.Name, Is.EqualTo("2026-01-02T03:04:05Z"), "text that looks like a date stays as it was");
        Assert.That(title.ServerTime, Is.EqualTo(new DateTimeOffset(2026, 12, 29, 23, 4, 7, 123, TimeSpan.Zero)));
        Assert.That(log.Single(), Does.Contain("req-1").And.Not.Contain("2026-01-02"));
    }

    [Test]
    public async Task The_games_own_json_and_language_settings_do_not_matter()
    {
        var culture = CultureInfo.CurrentCulture;
        JsonConvert.DefaultSettings = () => new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            MissingMemberHandling = MissingMemberHandling.Error,
        };
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            var title = await Client(new Script().Answer(200, Title)).GetTitleInfoAsync();
            Assert.That(title.ServerTime.UtcDateTime.Year, Is.EqualTo(2026));
        }
        finally
        {
            JsonConvert.DefaultSettings = null;
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    public void Nothing_is_sent_without_a_title_id()
    {
        var script = new Script();
        var error = Failure(Client(script, options => options.TitleId = ""));
        Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.NotConfigured));
        Assert.That(script.Requests, Is.Empty);
    }

    [Test]
    public void A_refusal_keeps_everything_the_service_said()
    {
        var script = new Script().Answer(400, Error("InvalidRequest", ",\"fields\":{\"name\":[\"Too long.\"]}"));
        var error = Failure(Client(script));
        Assert.That(error.Code, Is.EqualTo("InvalidRequest"));
        Assert.That(error.Message, Is.EqualTo("Said so."));
        Assert.That(error.HttpStatus, Is.EqualTo(400));
        Assert.That(error.RequestId, Is.EqualTo("req-2"));
        Assert.That(error.Fields["name"], Is.EqualTo(new[] { "Too long." }));
        Assert.That(script.Requests, Has.Count.EqualTo(1), "a refusal is not repeated");
    }

    [TestCase("\"reason\":\"Cheating\",\"expiresAt\":\"2027-01-02T03:04:05Z\"", "Cheating", 2027)]
    [TestCase("\"reason\":null,\"expiresAt\":null", null, null)]
    public void A_ban_says_why_and_until_when(string ban, string reason, int? year)
    {
        var script = new Script().Answer(403, Error("AccountBanned", ",\"ban\":{" + ban + "}"));
        var error = Failure(Client(script));
        Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.AccountBanned));
        Assert.That(error.Ban.Reason, Is.EqualTo(reason));
        Assert.That(error.Ban.ExpiresAt?.UtcDateTime.Year, Is.EqualTo(year));
        Assert.That(script.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Recovery_sends_what_the_service_expects_and_is_not_repeated()
    {
        const string nothing = "{\"data\":{},\"requestId\":\"r\"}";
        var script = new Script().Answer(200, nothing).Answer(200, nothing).Fail(true);
        var client = Client(script);
        await client.SendAccountRecoveryEmailAsync("ann@example.test");
        await client.ResetPasswordAsync("ann@example.test", "123456", "correct horse");
        Assert.That(script.Requests[0].Body, Is.EqualTo("{\"email\":\"ann@example.test\"}"));
        Assert.That(script.Requests[1].Body, Is.EqualTo(
            "{\"email\":\"ann@example.test\",\"code\":\"123456\",\"newPassword\":\"correct horse\"}"));
        Assert.ThrowsAsync<GameFabException>(() => client.SendAccountRecoveryEmailAsync("ann@example.test"));
        Assert.That(script.Requests, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Repeats_after_a_lost_connection_and_waits_longer_each_time()
    {
        var script = new Script().Fail(false).Fail(true).Answer(200, Title);
        await Client(script).GetTitleInfoAsync();
        Assert.That(waits, Has.Count.EqualTo(2));
        Assert.That(waits[0].TotalSeconds, Is.InRange(0.25, 0.5));
        Assert.That(waits[1].TotalSeconds, Is.InRange(0.5, 1));
    }

    [TestCase(false, GameFabErrorCodes.NetworkError)]
    [TestCase(true, GameFabErrorCodes.Timeout)]
    public void Gives_up_after_the_last_retry(bool timedOut, string code)
    {
        var script = new Script().Fail(timedOut).Fail(timedOut).Fail(timedOut);
        Assert.That(Failure(Client(script)).Code, Is.EqualTo(code));
        Assert.That(script.Requests, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Waits_as_long_as_the_service_says()
    {
        var script = new Script()
            .Answer(429, Error("RateLimited", ",\"retryAfterMs\":1500"))
            .Answer(503, "<html>", "3")
            .Answer(200, Title);
        await Client(script).GetTitleInfoAsync();
        Assert.That(waits, Is.EqualTo(new[] { TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(3) }));
    }

    [Test]
    public void Reports_a_long_limit_at_once()
    {
        var script = new Script().Answer(429, Error("RateLimited", ",\"retryAfterMs\":60000"));
        var error = Failure(Client(script));
        Assert.That(error.RetryAfter, Is.EqualTo(TimeSpan.FromMinutes(1)));
        Assert.That(waits, Is.Empty);
    }

    [TestCase(200, "<html>")]
    [TestCase(200, "")]
    [TestCase(200, "[]")]
    [TestCase(200, "{\"data\":{}}")]
    [TestCase(200, "{\"data\":null}")]
    [TestCase(301, null)]
    [TestCase(404, "Not here")]
    [TestCase(500, "{\"error\":\"text\"}")]
    public void An_answer_from_something_else_is_an_invalid_response(int status, string body)
    {
        var error = Failure(Client(new Script().Answer(status, body)));
        Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.InvalidResponse));
        Assert.That(error.HttpStatus, Is.EqualTo(status));
    }

    [Test]
    public void Cancelling_stops_the_call_while_it_waits()
    {
        var script = new Script().Fail(false);
        var client = Client(script);
        var stop = new CancellationTokenSource();
        client.Caller.Wait = (_, token) =>
        {
            stop.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        };
        Assert.CatchAsync<OperationCanceledException>(() => client.GetTitleInfoAsync(stop.Token));
        Assert.That(script.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public void The_real_wait_lasts_as_long_as_asked()
    {
        var script = new Script().Answer(429, Error("RateLimited", ",\"retryAfterMs\":200")).Answer(200, Title);
        var client = new GameFabClient(
            new GameFabOptions { TitleId = "AB12CD34", ApiAddress = "https://api.example.test" }, script,
            new MemoryStorage());
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.DoesNotThrowAsync(() => client.GetTitleInfoAsync());
        Assert.That(clock.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(200));
    }

    [Test]
    public void Callbacks_receive_the_result_or_the_failure()
    {
        TitleInfo title = null;
        GameFabException error = null;
        Client(new Script().Answer(200, Title)).GetTitleInfoAsync()
            .WithCallbacks(result => title = result, _ => Assert.Fail());
        Client(new Script().Answer(403, Error("ClientApiDisabled"))).GetTitleInfoAsync()
            .WithCallbacks(_ => Assert.Fail(), e => error = e);
        Assert.That(title.Environment, Is.EqualTo("staging"));
        Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.ClientApiDisabled));
    }

    [Test]
    public void Later_changes_to_the_options_do_not_reach_the_client()
    {
        GameFabOptions given = null;
        var script = new Script().Answer(200, Title);
        var client = Client(script, options => given = options);
        given.TitleId = "";
        Assert.DoesNotThrowAsync(() => client.GetTitleInfoAsync());
    }
}
