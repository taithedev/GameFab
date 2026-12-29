using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GameFab.Http
{
    /// <summary>One HTTP POST with a JSON body.</summary>
    public sealed class GameFabHttpRequest
    {
        /// <summary>The full address.</summary>
        public Uri Address { get; set; }
        /// <summary>The headers, without Content-Type.</summary>
        public IReadOnlyDictionary<string, string> Headers { get; set; }
        /// <summary>The JSON body.</summary>
        public string Body { get; set; }
        /// <summary>How long to wait for the answer.</summary>
        public int TimeoutSeconds { get; set; }
    }

    /// <summary>An HTTP answer of any status.</summary>
    public sealed class GameFabHttpResponse
    {
        /// <summary>The HTTP status.</summary>
        public int Status { get; set; }
        /// <summary>The body as text.</summary>
        public string Body { get; set; }
        /// <summary>The Retry-After header, or null.</summary>
        public string RetryAfter { get; set; }
    }

    /// <summary>
    /// Sends requests. Replace it to use another HTTP library, or to test a game without a network.
    /// </summary>
    public interface IGameFabTransport
    {
        /// <summary>
        /// Sends the request once, without following redirects. Returns the answer whatever its status is. Throws
        /// <see cref="GameFabTransportException"/> when there was none.
        /// </summary>
        Task<GameFabHttpResponse> SendAsync(GameFabHttpRequest request, CancellationToken cancellationToken);
    }

    /// <summary>There was no HTTP answer.</summary>
    public sealed class GameFabTransportException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public GameFabTransportException(string message, bool timedOut, Exception inner = null)
            : base(message, inner)
        {
            TimedOut = timedOut;
        }

        /// <summary>True when the time ran out, false for every other network failure.</summary>
        public bool TimedOut { get; }
    }
}
