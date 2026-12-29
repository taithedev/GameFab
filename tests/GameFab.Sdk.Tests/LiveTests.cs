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

    private static GameFabClient Client(string title, string environment)
    {
        var address = Environment.GetEnvironmentVariable("GAMEFAB_TEST_API");
        if (string.IsNullOrEmpty(address)) Assert.Ignore("GAMEFAB_TEST_API is not set.");
        return new GameFabClient(
            new GameFabOptions { ApiAddress = address, TitleId = title, Environment = environment },
            new HttpClientTransport());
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
}
