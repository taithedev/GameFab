using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace GameFab.Http
{
    /// <summary>Whether a call may be sent again when its first answer was lost.</summary>
    internal enum Repeat
    {
        /// <summary>No: the first attempt may have worked, and a second would fail or act twice.</summary>
        Never,
        /// <summary>Yes: a second attempt changes nothing more.</summary>
        Safely,
        /// <summary>Yes, with a key that lets the service recognise the second attempt.</summary>
        WithKey,
    }

    /// <summary>Turns an operation into a request, and its answer into a result or an exception.</summary>
    internal sealed class Caller
    {
        private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(10);

        // Its own serializer, so that settings the game makes for Newtonsoft.Json do not change GameFab's calls.
        private static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver(),
            Culture = CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore,
            TypeNameHandling = TypeNameHandling.None,
        });

        private readonly GameFabOptions options;
        private readonly IGameFabTransport transport;
        private readonly Random random = new Random();

        internal Caller(GameFabOptions options, IGameFabTransport transport)
        {
            this.options = options;
            this.transport = transport;
        }

        /// <summary>Waits between attempts. Tests replace it.</summary>
        internal Func<TimeSpan, CancellationToken, Task> Wait { get; set; } = WaitOnThisThread;

        /// <summary>Calls an operation, and tries again after a passing failure.</summary>
        /// <param name="operation">Its family and name.</param>
        /// <param name="input">Its input. Fields that are null are sent as null.</param>
        /// <param name="accessToken">The player's access token, or null for a call that needs none.</param>
        /// <param name="repeat">What to do when it is not known whether an attempt had an effect.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        internal async Task<T> CallAsync<T>(
            string operation, JObject input, string accessToken, Repeat repeat, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var problem = options.FindProblem();
            if (problem != null)
            {
                throw new GameFabException(
                    GameFabErrorCodes.NotConfigured, problem + " Set it in Project Settings > GameFab.");
            }

            var headers = new Dictionary<string, string>
            {
                ["X-GameFab-Title"] = options.TitleId,
                ["X-GameFab-Environment"] = options.Environment,
            };
            if (accessToken != null) headers["Authorization"] = "Bearer " + accessToken;
            if (repeat == Repeat.WithKey) headers["Idempotency-Key"] = Guid.NewGuid().ToString("N");
            var request = new GameFabHttpRequest
            {
                Address = new Uri(options.ApiAddress.TrimEnd('/') + "/v1/" + operation),
                Headers = headers,
                Body = input.ToString(Formatting.None),
                TimeoutSeconds = options.TimeoutSeconds,
            };

            for (var attempt = 0; ; attempt++)
            {
                TimeSpan wait;
                try
                {
                    return await AttemptAsync<T>(operation, request, cancellationToken);
                }
                catch (GameFabException error) when (attempt < options.MaxRetries && CanRepeat(error, repeat))
                {
                    wait = error.RetryAfter ?? Backoff(attempt);
                }
                await Wait(wait, cancellationToken);
            }
        }

        private async Task<T> AttemptAsync<T>(
            string operation, GameFabHttpRequest request, CancellationToken cancellationToken)
        {
            var clock = Stopwatch.StartNew();
            GameFabHttpResponse response;
            try
            {
                response = await transport.SendAsync(request, cancellationToken);
            }
            catch (GameFabTransportException error)
            {
                options.Log?.Invoke($"GameFab {operation}: {error.Message} ({clock.ElapsedMilliseconds} ms)");
                throw error.TimedOut
                    ? new GameFabException(GameFabErrorCodes.Timeout, "GameFab did not answer in time.", inner: error)
                    : new GameFabException(
                        GameFabErrorCodes.NetworkError, "GameFab could not be reached: " + error.Message, inner: error);
            }

            var body = Read(response.Body);
            var requestId = Text(body?["requestId"]);
            options.Log?.Invoke(
                $"GameFab {operation}: {response.Status} ({clock.ElapsedMilliseconds} ms, request {requestId ?? "unknown"})");

            if (response.Status != 200) throw Refusal(response, body, requestId);
            try
            {
                if (body?["data"] is JObject data) return data.ToObject<T>(Serializer);
            }
            catch (JsonException error)
            {
                throw Unreadable(response, requestId, error);
            }
            throw Unreadable(response, requestId);
        }

        private static GameFabException Refusal(GameFabHttpResponse response, JObject body, string requestId)
        {
            var error = body?["error"] as JObject;
            var code = Text(error?["code"]);
            var retryAfter = RetryAfter(response, error);
            // A proxy or load balancer in front of the service answers in its own format.
            if (code == null) return Unreadable(response, requestId, null, retryAfter);

            Dictionary<string, string[]> fields = null;
            if (error["fields"] is JObject given)
            {
                fields = new Dictionary<string, string[]>();
                foreach (var field in given.Properties())
                {
                    var messages = new List<string>();
                    if (field.Value is JArray list)
                    {
                        foreach (var item in list) messages.Add(Text(item) ?? item.ToString());
                    }
                    fields[field.Name] = messages.ToArray();
                }
            }
            return new GameFabException(
                code, Text(error["message"]) ?? code, response.Status, requestId, fields, retryAfter,
                Ban(error["ban"] as JObject));
        }

        private static GameFabBan Ban(JObject ban)
        {
            if (ban == null) return null;
            var end = Text(ban["expiresAt"]);
            if (end == null) return new GameFabBan(Text(ban["reason"]), null);
            // An end that cannot be read must not turn into a permanent ban.
            return DateTimeOffset.TryParse(
                end, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiresAt)
                ? new GameFabBan(Text(ban["reason"]), expiresAt)
                : null;
        }

        private static GameFabException Unreadable(
            GameFabHttpResponse response, string requestId, Exception inner = null, TimeSpan? retryAfter = null) =>
            new GameFabException(
                GameFabErrorCodes.InvalidResponse,
                $"The answer (HTTP {response.Status}) is not one that GameFab gives. Check the API address.",
                response.Status, requestId, null, retryAfter, null, inner);

        private static bool CanRepeat(GameFabException error, Repeat repeat)
        {
            if (error.RetryAfter > LongestWait) return false;
            switch (error.HttpStatus)
            {
                case 429:
                    return true;
                case 0:
                case 502:
                case 503:
                case 504:
                    return repeat != Repeat.Never;
                default:
                    return false;
            }
        }

        // 0.5 s, 1 s, 2 s and so on, less a random part so that many games do not return at the same moment.
        private TimeSpan Backoff(int attempt)
        {
            var seconds = Math.Min(0.5 * Math.Pow(2, attempt), LongestWait.TotalSeconds);
            return TimeSpan.FromSeconds(seconds * (0.5 + 0.5 * random.NextDouble()));
        }

        private static TimeSpan? RetryAfter(GameFabHttpResponse response, JObject error)
        {
            if (error?["retryAfterMs"] is JValue exact && exact.Type == JTokenType.Integer)
                return TimeSpan.FromMilliseconds(Math.Max(0, exact.Value<long>()));
            return int.TryParse(response.RetryAfter, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
                ? TimeSpan.FromSeconds(seconds)
                : (TimeSpan?)null;
        }

        private static string Text(JToken token) =>
            token != null && token.Type == JTokenType.String ? token.Value<string>() : null;

        private static JObject Read(string body)
        {
            try
            {
                using (var reader = new JsonTextReader(new StringReader(body ?? "")))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    return JToken.ReadFrom(reader) as JObject;
                }
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // Task.Delay needs a timer thread, which WebGL does not have. In Unity, Task.Yield returns on the next frame.
        private static async Task WaitOnThisThread(TimeSpan time, CancellationToken cancellationToken)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < time)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
            }
        }
    }
}
