using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameFab;
using GameFab.Http;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

/// <summary>
/// Calls a running GameFab API. Set GAMEFAB_TEST_API and GAMEFAB_TEST_TITLE to run it, and
/// GAMEFAB_TEST_KEY (a secret key of the development environment) for what only a server can prepare. It is skipped otherwise.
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

    [Test]
    public async Task A_guest_adds_a_password_and_moves_to_another_device()
    {
        var name = "g" + Unique();
        var phone = Client(TestTitle, "development");
        var guest = await phone.LoginAsGuestAsync();
        Assert.That(Code(() => phone.UnlinkGuestAsync()), Is.EqualTo(GameFabErrorCodes.LastIdentity));
        await phone.AddUsernamePasswordAsync("correct horse", username: name);
        Assert.That(Code(() => phone.AddUsernamePasswordAsync("correct horse", username: name + "x")),
            Is.EqualTo(GameFabErrorCodes.AccountAlreadyLinked));

        var storage = new MemoryStorage();
        var headset = Client(TestTitle, "development", storage);
        Assert.That((await headset.LoginWithUsernameAsync(name, "correct horse")).PlayerId, Is.EqualTo(guest.PlayerId));
        await headset.LinkGuestAsync();
        Assert.That((await Client(TestTitle, "development", storage).LoginAsGuestAsync(createAccount: false)).PlayerId,
            Is.EqualTo(guest.PlayerId));

        await phone.ChangePasswordAsync("correct horse", "battery staple");
        Assert.That(Code(() => headset.GetAccountInfoAsync()), Is.EqualTo(GameFabErrorCodes.SessionEnded));
        Assert.That((await phone.GetAccountInfoAsync()).Username, Is.EqualTo(name));
    }

    [Test]
    public async Task A_custom_id_moves_only_by_force()
    {
        var id = "custom-" + Unique();
        var one = Client(TestTitle, "development");
        var two = Client(TestTitle, "development");
        await one.LoginAsGuestAsync();
        await two.LoginAsGuestAsync();
        await one.LinkCustomIdAsync(id);
        Assert.That(Code(() => two.LinkCustomIdAsync(id)), Is.EqualTo(GameFabErrorCodes.IdentityAlreadyLinked));
        await two.LinkCustomIdAsync(id, forceLink: true);
        Assert.That(Code(() => one.UnlinkCustomIdAsync(id)), Is.EqualTo(GameFabErrorCodes.IdentityNotLinked));
        await two.UnlinkCustomIdAsync();
        Assert.That((await two.GetAccountInfoAsync()).Identities.Single().Provider, Is.EqualTo("guest"));
    }

    /// <summary>
    /// What a trusted server does. The package has no such calls, because a game must never hold a secret key.
    /// </summary>
    private static async Task<JObject> AsServer(string operation, string body)
    {
        var key = Environment.GetEnvironmentVariable("GAMEFAB_TEST_KEY");
        if (string.IsNullOrEmpty(key)) Assert.Ignore("GAMEFAB_TEST_KEY is not set.");
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
        using var message = new HttpRequestMessage(
            HttpMethod.Post, Environment.GetEnvironmentVariable("GAMEFAB_TEST_API") + "/v1/" + operation)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        message.Headers.Add("X-SecretKey", key);
        var answer = await http.SendAsync(message);
        var text = await answer.Content.ReadAsStringAsync();
        Assert.That(answer.IsSuccessStatusCode, Is.True, text);
        return (JObject)JObject.Parse(text)["data"];
    }

    private static async Task<string> Publish(string item) =>
        (string)(await AsServer("Catalog/CreateDraftItem", "{\"publish\":true,\"item\":" + item + "}"))["item"]["id"];

    [Test]
    public async Task A_player_buys_with_currency_once_and_uses_the_item_up()
    {
        var friendly = "potion-" + Unique();
        var gold = await Publish("{\"type\":\"currency\",\"title\":{\"NEUTRAL\":\"Gold\"}}");
        var potion = await Publish(
            "{\"type\":\"catalogItem\",\"title\":{\"NEUTRAL\":\"Potion\",\"de\":\"Trank\"}," +
            "\"tags\":[],\"displayProperties\":{\"level\":3}," +
            "\"alternateIds\":[{\"type\":\"FriendlyId\",\"value\":\"" + friendly + "\"}]," +
            "\"priceOptions\":{\"prices\":[{\"unitAmount\":2,\"amounts\":[{\"itemId\":\"" + gold + "\",\"amount\":30}]}]}}");
        var client = Client(TestTitle, "development");
        await client.LoginAsGuestAsync();
        await AsServer("Inventory/AddInventoryItems",
            "{\"entity\":{\"id\":\"" + client.PlayerId + "\"},\"item\":{\"id\":\"" + gold + "\"},\"amount\":50}");

        var item = await client.GetItemByFriendlyIdAsync(friendly);
        Assert.That(item.Id, Is.EqualTo(potion));
        Assert.That(item.GetTitle("de"), Is.EqualTo("Trank"));
        Assert.That(item.GetTitle("fr"), Is.EqualTo("Potion"));
        Assert.That((int)item.DisplayProperties["level"], Is.EqualTo(3));
        Assert.That((await client.GetItemsAsync(new[] { potion, gold })).Count, Is.EqualTo(2));
        Assert.That((await client.SearchItemsAsync(new SearchItemsRequest { Search = "Potion", Count = 100 })).Items
            .Select(one => one.Id), Does.Contain(potion));

        var purchase = new PurchaseRequest(item.Id, item.PriceOptions.Prices[0]);
        var bought = await client.PurchaseItemAsync(purchase);
        var repeated = await client.PurchaseItemAsync(purchase);
        Assert.That(repeated.TransactionIds, Is.EqualTo(bought.TransactionIds));
        Assert.That(Code(() => client.PurchaseItemAsync(new PurchaseRequest(item.Id, item.PriceOptions.Prices[0]))),
            Is.EqualTo(GameFabErrorCodes.InsufficientFunds));

        var use = new SubtractRequest(potion);
        await client.SubtractItemAsync(use);
        await client.SubtractItemAsync(use);
        Assert.That(Code(() => client.SubtractItemAsync(new SubtractRequest(potion, 5))),
            Is.EqualTo(GameFabErrorCodes.ItemNotOwned));
        Assert.That(Code(() => client.SubtractItemAsync(new SubtractRequest(gold, 5))),
            Is.EqualTo(GameFabErrorCodes.PlayerOperationDisabled));

        var held = (await client.GetInventoryItemsAsync()).Items.ToDictionary(one => one.Id, one => one.Amount);
        Assert.That(held[gold], Is.EqualTo(20));
        Assert.That(held[potion], Is.EqualTo(1));
        var history = await client.GetTransactionHistoryAsync(count: 2);
        Assert.That(history.Transactions.Select(one => one.OperationType), Is.EqualTo(new[] { "Subtract", "Purchase" }));
        Assert.That(history.ContinuationToken, Is.Not.Null);
        history = await client.GetTransactionHistoryAsync(count: 2, continuationToken: history.ContinuationToken);
        Assert.That(history.Transactions.Single().OperationType, Is.EqualTo("Add"));
    }

    [Test]
    public async Task Saves_survive_and_a_second_device_cannot_overwrite_them_unseen()
    {
        var storage = new MemoryStorage();
        var one = Client(TestTitle, "development", storage);
        await one.LoginAsGuestAsync();
        const string save = "{ \"level\": 7, \"at\": \"2026-01-02T03:04:05Z\" }";
        var version = await one.UpdatePlayerDataAsync(
            new Dictionary<string, string> { ["save"] = save, ["old"] = "x" }, expectedDataVersion: 0);

        var two = Client(TestTitle, "development", storage);
        await two.LoginAsGuestAsync();
        var read = await two.GetPlayerDataAsync();
        Assert.That(read.Data["save"].Value, Is.EqualTo(save), "it comes back exactly");
        Assert.That(read.DataVersion, Is.EqualTo(version));
        await two.UpdatePlayerDataAsync(new Dictionary<string, string> { ["old"] = null }, read.DataVersion);
        Assert.That(Code(() => one.UpdatePlayerDataAsync(
            new Dictionary<string, string> { ["save"] = "{}" }, version)), Is.EqualTo(GameFabErrorCodes.Conflict));

        var stranger = Client(TestTitle, "development");
        await stranger.LoginAsGuestAsync();
        Assert.That((await stranger.GetPlayerDataAsync(playerId: one.PlayerId)).Data, Is.Empty);
        await one.UpdatePlayerDataAsync(new Dictionary<string, string> { ["save"] = save }, isPublic: true);
        Assert.That((await stranger.GetPlayerDataAsync(new[] { "save" }, one.PlayerId)).Data["save"].Permission,
            Is.EqualTo("Public"));
        Assert.That((await one.GetPlayerReadOnlyDataAsync()).Data, Is.Empty);
    }

    [Test]
    public async Task A_player_reads_the_configuration_news_and_time_and_writes_an_event()
    {
        var key = "k" + Unique();
        await AsServer("Admin/SetTitleData", "{\"key\":\"" + key + "\",\"value\":\"on\"}");
        await AsServer("Admin/AddNews", "{\"title\":\"Hello\",\"body\":\"World\"}");
        var client = Client(TestTitle, "development");
        await client.LoginAsGuestAsync();
        Assert.That((await client.GetTitleDataAsync(new[] { key }))[key], Is.EqualTo("on"));
        Assert.That((await client.GetTitleNewsAsync()).First().Body, Is.EqualTo("World"));
        Assert.That(await client.GetMessageOfTheDayAsync(), Is.Null);
        Assert.That(await client.GetServerTimeAsync(), Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)));
        Assert.That(await client.WritePlayerEventAsync("level_completed", new JObject { ["level"] = 3 }), Is.Not.Empty);
    }

    [Test]
    public async Task A_reported_and_banned_player_learns_why()
    {
        var good = Client(TestTitle, "development");
        var bad = Client(TestTitle, "development");
        await good.LoginAsGuestAsync();
        await bad.LoginAsGuestAsync();
        var left = await good.ReportPlayerAsync(bad.PlayerId, "Cheats.");
        Assert.That(await good.ReportPlayerAsync(bad.PlayerId), Is.LessThan(left));

        await AsServer("Admin/BanUsers",
            "{\"bans\":[{\"playerId\":\"" + bad.PlayerId + "\",\"reason\":\"Cheating\",\"durationInHours\":2}]}");

        foreach (var call in new AsyncTestDelegate[] { () => bad.GetAccountInfoAsync(), () => bad.LoginAsGuestAsync() })
        {
            var error = Assert.ThrowsAsync<GameFabException>(call);
            Assert.That(error.Code, Is.EqualTo(GameFabErrorCodes.AccountBanned));
            Assert.That(error.Ban.Reason, Is.EqualTo("Cheating"));
            Assert.That(error.Ban.ExpiresAt, Is.EqualTo(DateTimeOffset.UtcNow.AddHours(2)).Within(TimeSpan.FromMinutes(5)));
        }
    }

    private static string Code(AsyncTestDelegate call) => Assert.ThrowsAsync<GameFabException>(call).Code;
}
