using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GameFab;
using GameFab.Http;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

/// <summary>How a session is kept and renewed, against a small service whose answers can be lost.</summary>
public sealed class SessionTests
{
    private sealed class Service : IGameFabTransport
    {
        private int issued;
        public string Access;
        public string Refresh;
        public string Player = "player-1";
        public int Refreshes;
        public bool Ended;
        public bool Offline;
        public int LoseAnswers;
        public TaskCompletionSource<bool> HoldRefresh;
        public readonly List<GameFabHttpRequest> Requests = new List<GameFabHttpRequest>();

        public async Task<GameFabHttpResponse> SendAsync(GameFabHttpRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (Offline) throw new GameFabTransportException("no route", false);
            var operation = request.Address.Segments.Last();
            var input = JObject.Parse(request.Body);
            if (operation == "RefreshSession")
            {
                Refreshes++;
                if (HoldRefresh != null) await HoldRefresh.Task;
                if (Ended || (string)input["refreshToken"] != Refresh) return Refuse(401, "SessionEnded");
                // The old token keeps working while the answer is lost, as in the real service.
                if (Lost()) throw new GameFabTransportException("lost", true);
                return Issue();
            }
            if (operation.StartsWith("Login") || operation == "RegisterPlayer")
            {
                if (Lost()) throw new GameFabTransportException("lost", true);
                return Issue();
            }
            if (Ended || request.Headers["Authorization"] != "Bearer " + Access) return Refuse(401, "Unauthenticated");
            return Answer(new JObject
            {
                ["playerId"] = Player, ["createdAt"] = "2026-12-29T23:04:07Z", ["identities"] = new JArray(),
            });
        }

        private bool Lost() => LoseAnswers-- > 0;

        private GameFabHttpResponse Issue()
        {
            issued++;
            Access = "access-" + issued;
            Refresh = "refresh-" + issued;
            return Answer(new JObject
            {
                ["playerId"] = Player, ["accessToken"] = Access, ["refreshToken"] = Refresh,
                ["newlyCreated"] = issued == 1, ["previousLoginAt"] = null,
            });
        }

        private static GameFabHttpResponse Answer(JObject data) =>
            new GameFabHttpResponse { Status = 200, Body = new JObject { ["data"] = data, ["requestId"] = "r" }.ToString() };

        private static GameFabHttpResponse Refuse(int status, string code) => new GameFabHttpResponse
        {
            Status = status,
            Body = "{\"error\":{\"code\":\"" + code + "\",\"message\":\"No.\"},\"requestId\":\"r\"}",
        };
    }

    private Service service;
    private MemoryStorage storage;

    [SetUp]
    public void Start()
    {
        service = new Service();
        storage = new MemoryStorage();
    }

    private GameFabClient Client(string environment = "production")
    {
        var client = new GameFabClient(
            new GameFabOptions
            {
                TitleId = "AB12CD34", Environment = environment, ApiAddress = "https://api.example.test",
            },
            service, storage);
        client.Caller.Wait = (_, __) => Task.CompletedTask;
        return client;
    }

    private static string Code(AsyncTestDelegate call) => Assert.ThrowsAsync<GameFabException>(call).Code;
    private string Stored => storage.Values.Single(pair => pair.Key.EndsWith("refreshToken")).Value;

    [Test]
    public async Task The_guest_key_is_random_saved_first_and_used_again()
    {
        service.Offline = true;
        Assert.That(Code(() => Client().LoginAsGuestAsync()), Is.EqualTo(GameFabErrorCodes.NetworkError));
        var key = storage.Values.Single().Value;
        Assert.That(key, Does.Match("^[0-9a-f]{64}$"));

        service.Offline = false;
        await Client().LoginAsGuestAsync();
        Assert.That((string)JObject.Parse(service.Requests.Last().Body)["guestKey"], Is.EqualTo(key));

        await Client("staging").LoginAsGuestAsync();
        Assert.That((string)JObject.Parse(service.Requests.Last().Body)["guestKey"], Is.Not.EqualTo(key));
    }

    [Test]
    public async Task An_expired_access_token_is_replaced_without_the_game_noticing()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        service.Access = "something newer";
        await client.GetAccountInfoAsync();
        Assert.That(service.Refreshes, Is.EqualTo(1));
        Assert.That(Stored, Is.EqualTo(service.Refresh));
    }

    [Test]
    public async Task Many_calls_at_once_share_one_refresh()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        service.Access = "something newer";
        service.HoldRefresh = new TaskCompletionSource<bool>();
        var calls = Enumerable.Range(0, 10).Select(_ => client.GetPlayerProfileAsync()).ToArray();
        var stop = new CancellationTokenSource();
        var impatient = client.GetPlayerProfileAsync(null, stop.Token);
        stop.Cancel();
        Assert.CatchAsync<OperationCanceledException>(() => impatient);
        service.HoldRefresh.SetResult(true);
        await Task.WhenAll(calls);
        Assert.That(service.Refreshes, Is.EqualTo(1));
    }

    [Test]
    public async Task A_lost_refresh_answer_does_not_sign_the_player_out()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        service.Access = "something newer";
        service.LoseAnswers = 3;
        Assert.That(Code(() => client.GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.Timeout));
        Assert.That(client.IsSignedIn, Is.True);
        await client.GetAccountInfoAsync();
        Assert.That(await Client().ResumeSessionAsync(), Is.True);
    }

    [Test]
    public async Task An_ended_session_is_forgotten_and_announced_once()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        var announced = 0;
        client.SessionEnded += () => announced++;
        service.Ended = true;
        Assert.That(Code(() => client.GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That(Code(() => client.GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That(announced, Is.EqualTo(1));
        Assert.That(client.PlayerId, Is.Null);
        Assert.That(await Client().ResumeSessionAsync(), Is.False);
    }

    [Test]
    public async Task Resuming_offline_keeps_the_sign_in()
    {
        await Client().LoginAsGuestAsync();
        service.Offline = true;
        Assert.That(Code(() => Client().ResumeSessionAsync()), Is.EqualTo(GameFabErrorCodes.NetworkError));
        service.Offline = false;
        Assert.That(await Client().ResumeSessionAsync(), Is.True);
    }

    [Test]
    public async Task Logging_out_offline_still_signs_out_here()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        service.Offline = true;
        Assert.That(Code(() => client.LogoutAsync()), Is.EqualTo(GameFabErrorCodes.NetworkError));
        Assert.That(client.IsSignedIn, Is.False);
        Assert.That(await Client().ResumeSessionAsync(), Is.False);
    }

    [Test]
    public async Task Logging_out_of_an_ended_session_is_not_an_error()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        client.SessionEnded += Assert.Fail;
        service.Ended = true;
        await client.LogoutAsync();
        Assert.That(client.IsSignedIn, Is.False);
    }

    [Test]
    public async Task A_call_is_never_sent_as_the_next_player()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        service.Access = "something newer";
        service.HoldRefresh = new TaskCompletionSource<bool>();
        var call = client.UpdateProfileAsync(new UpdateProfileRequest { DisplayName = "One" });
        service.Player = "player-2";
        await client.LoginWithCustomIdAsync("two");
        service.HoldRefresh.SetResult(true);
        Assert.That(Code(() => call), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That(client.PlayerId, Is.EqualTo("player-2"));
        Assert.That(service.Requests.Count(r => r.Address.AbsolutePath.EndsWith("UpdateProfile")), Is.EqualTo(1));
    }

    [Test]
    public void Registering_is_not_repeated_after_a_lost_answer()
    {
        service.LoseAnswers = 1;
        var request = new RegisterPlayerRequest { Username = "ann", Password = "correct horse" };
        Assert.That(Code(() => Client().RegisterPlayerAsync(request)), Is.EqualTo(GameFabErrorCodes.Timeout));
        Assert.That(service.Requests, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Profile_changes_carry_a_key_and_only_what_changed()
    {
        var client = Client();
        await client.LoginAsGuestAsync();
        await client.UpdateProfileAsync(new UpdateProfileRequest { DisplayName = "Ann", Language = "" });
        var sent = service.Requests.Last();
        Assert.That(sent.Headers["Idempotency-Key"], Has.Length.EqualTo(32));
        Assert.That(sent.Body, Is.EqualTo("{\"displayName\":\"Ann\",\"language\":null}"));
    }

    [Test]
    public void Player_calls_need_a_player()
    {
        Assert.That(Code(() => Client().GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That(service.Requests, Is.Empty);
    }
}
