using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameFab;
using GameFab.Http;
using NUnit.Framework;

/// <summary>
/// Calls a running GameFab API. Set GAMEFAB_TEST_API and GAMEFAB_TEST_TITLE to run it; it is skipped otherwise.
/// </summary>
public sealed class LiveTests
{
    /// <summary>.NET's networking in place of Unity's, which needs the Editor or a player.</summary>
    private sealed class HttpClientTransport : IGameFabTransport
    {
        private static readonly HttpClient Http =
            new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false });

        public async Task<GameFabHttpResponse> SendAsync(GameFabHttpRequest request, CancellationToken cancellationToken)
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, request.Address)
            {
                Content = new StringContent(request.Body, Encoding.UTF8, "application/json"),
            };
            foreach (var header in request.Headers) message.Headers.Add(header.Key, header.Value);
            try
            {
                using var answer = await Http.SendAsync(message, cancellationToken);
                answer.Headers.TryGetValues("Retry-After", out var retryAfter);
                return new GameFabHttpResponse
                {
                    Status = (int)answer.StatusCode,
                    Body = await answer.Content.ReadAsStringAsync(),
                    RetryAfter = retryAfter?.FirstOrDefault(),
                };
            }
            catch (HttpRequestException error)
            {
                throw new GameFabTransportException(error.Message, false, error);
            }
        }
    }

    private static GameFabClient Client(string title, string environment, IGameFabStorage storage = null)
    {
        var address = Environment.GetEnvironmentVariable("GAMEFAB_TEST_API");
        if (string.IsNullOrEmpty(address)) Assert.Ignore("GAMEFAB_TEST_API is not set.");
        return new GameFabClient(
            new GameFabOptions { ApiAddress = address, TitleId = title, Environment = environment },
            new HttpClientTransport(), storage ?? new MemoryStorage());
    }

    private static string TestTitle => Environment.GetEnvironmentVariable("GAMEFAB_TEST_TITLE") ?? "";

    [Test]
    public async Task Connects_to_a_real_title()
    {
        var title = await Client(TestTitle, "development").GetTitleInfoAsync();
        Assert.That(title.TitleId, Is.EqualTo(TestTitle));
        Assert.That(title.Name, Is.Not.Empty);
        Assert.That(title.Environment, Is.EqualTo("development"));
        Assert.That(title.ServerTime, Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)));
    }

    [TestCase("ZZZZZZZZ", "production")]
    [TestCase(null, "not-there")]
    public void A_wrong_title_or_environment_is_reported(string title, string environment)
    {
        var client = Client(title ?? TestTitle, environment);
        var error = Assert.ThrowsAsync<GameFabException>(() => client.GetTitleInfoAsync());
        Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.TitleNotFound));
        Assert.That(error.RequestId, Is.Not.Empty);
    }

    private static string Unique() => Guid.NewGuid().ToString("N").Substring(0, 12);

    [Test]
    public async Task A_guest_comes_back_after_a_restart_and_after_logging_out()
    {
        var storage = new MemoryStorage();
        var first = Client(TestTitle, "development", storage);
        var login = await first.LoginAsGuestAsync();
        Assert.That(login.NewlyCreated, Is.True);

        var restarted = Client(TestTitle, "development", storage);
        Assert.That(await restarted.ResumeSessionAsync(), Is.True);
        Assert.That(restarted.PlayerId, Is.EqualTo(login.PlayerId));
        var account = await restarted.GetAccountInfoAsync();
        Assert.That(account.PlayerId, Is.EqualTo(login.PlayerId));
        Assert.That(account.Identities.Single().Provider, Is.EqualTo("guest"));

        await restarted.LogoutAsync();
        Assert.That(await Client(TestTitle, "development", storage).ResumeSessionAsync(), Is.False);
        var again = await restarted.LoginAsGuestAsync(createAccount: false);
        Assert.That(again.PlayerId, Is.EqualTo(login.PlayerId));
        Assert.That(again.PreviousLoginAt, Is.Not.Null);
    }

    [Test]
    public async Task An_account_registers_changes_its_profile_and_signs_in_elsewhere()
    {
        var name = "p" + Unique();
        var client = Client(TestTitle, "development");
        var made = await client.RegisterPlayerAsync(new RegisterPlayerRequest
        {
            Username = name, Email = name + "@example.test", Password = "correct horse", DisplayName = "Zoë",
        });
        var profile = await client.UpdateProfileAsync(new UpdateProfileRequest { Language = "pt-BR" });
        Assert.That(profile.DisplayName, Is.EqualTo("Zoë"));
        Assert.That(profile.Language, Is.EqualTo("pt-BR"));
        profile = await client.UpdateProfileAsync(new UpdateProfileRequest { Language = "" });
        Assert.That(profile.Language, Is.Null);

        var other = Client(TestTitle, "development");
        Assert.That((await other.LoginWithUsernameAsync(name, "correct horse")).PlayerId, Is.EqualTo(made.PlayerId));
        Assert.That((await other.LoginWithEmailAsync(name + "@example.test", "correct horse")).PlayerId,
            Is.EqualTo(made.PlayerId));
        Assert.That((await other.GetPlayerProfileAsync(made.PlayerId)).PlayerId, Is.EqualTo(made.PlayerId));

        Assert.That(Code(() => other.LoginWithUsernameAsync(name, "wrong horse")),
            Is.EqualTo(GameFabErrorCodes.InvalidCredentials));
        Assert.That(Code(() => other.RegisterPlayerAsync(
            new RegisterPlayerRequest { Username = name, Password = "correct horse" })),
            Is.EqualTo(GameFabErrorCodes.UsernameTaken));
    }

    [Test]
    public async Task Logging_out_everywhere_ends_the_other_devices()
    {
        var id = "custom-" + Unique();
        var one = Client(TestTitle, "development");
        var two = Client(TestTitle, "development");
        Assert.That(Code(() => one.LoginWithCustomIdAsync(id)), Is.EqualTo(GameFabErrorCodes.AccountNotFound));
        await one.LoginWithCustomIdAsync(id, createAccount: true);
        await two.LoginWithCustomIdAsync(id);
        var ended = 0;
        two.SessionEnded += () => ended++;

        await one.LogoutAsync(everywhere: true);
        Assert.That(Code(() => two.GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That(ended, Is.EqualTo(1));
        Assert.That(two.IsSignedIn, Is.False);
    }

    private static string Code(AsyncTestDelegate call) => Assert.ThrowsAsync<GameFabException>(call).Code;
}
