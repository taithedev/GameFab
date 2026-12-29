using System;
using System.Collections.Generic;

namespace GameFab
{
    /// <summary>
    /// The values of <see cref="GameFabException.Code"/>. The service can add codes, so treat one that you do not
    /// know as a general failure.
    /// </summary>
    public static class GameFabErrorCodes
    {
        /// <summary>The title ID, environment or API address is missing or not valid. Nothing was sent.</summary>
        public const string NotConfigured = "NotConfigured";
        /// <summary>The service could not be reached.</summary>
        public const string NetworkError = "NetworkError";
        /// <summary>No answer came in time.</summary>
        public const string Timeout = "Timeout";
        /// <summary>The answer did not come from GameFab, or could not be read.</summary>
        public const string InvalidResponse = "InvalidResponse";

        /// <summary>The service refused the request's contents. See <see cref="GameFabException.Fields"/>.</summary>
        public const string InvalidRequest = "InvalidRequest";
        /// <summary>The call needs a credential that was missing or is no longer valid.</summary>
        public const string Unauthenticated = "Unauthenticated";
        /// <summary>The caller may not do this.</summary>
        public const string Forbidden = "Forbidden";
        /// <summary>The title's access policy does not allow this call.</summary>
        public const string DeniedByPolicy = "DeniedByPolicy";
        /// <summary>The developer has turned off calls from games for this environment.</summary>
        public const string ClientApiDisabled = "ClientApiDisabled";
        /// <summary>There is no such title or environment.</summary>
        public const string TitleNotFound = "TitleNotFound";
        /// <summary>Too many calls. See <see cref="GameFabException.RetryAfter"/>.</summary>
        public const string RateLimited = "RateLimited";
        /// <summary>Something went wrong inside the service.</summary>
        public const string InternalError = "InternalError";
        /// <summary>The service is starting or under maintenance.</summary>
        public const string NotReady = "NotReady";
    }

    /// <summary>A GameFab call that did not succeed.</summary>
    public sealed class GameFabException : Exception
    {
        private static readonly IReadOnlyDictionary<string, string[]> NoFields = new Dictionary<string, string[]>();

        internal GameFabException(
            string code,
            string message,
            int httpStatus = 0,
            string requestId = null,
            IReadOnlyDictionary<string, string[]> fields = null,
            TimeSpan? retryAfter = null,
            Exception inner = null)
            : base(message, inner)
        {
            Code = code;
            HttpStatus = httpStatus;
            RequestId = requestId;
            Fields = fields ?? NoFields;
            RetryAfter = retryAfter;
        }

        /// <summary>What went wrong. One of <see cref="GameFabErrorCodes"/>, or a newer code.</summary>
        public string Code { get; }

        /// <summary>The HTTP status, or 0 when there was no answer.</summary>
        public int HttpStatus { get; }

        /// <summary>Identifies the call in GameFab's logs, or null when there was no answer.</summary>
        public string RequestId { get; }

        /// <summary>What is wrong with each field of the request. Empty when that is not the problem.</summary>
        public IReadOnlyDictionary<string, string[]> Fields { get; }

        /// <summary>How long to wait before trying again, when the service said so.</summary>
        public TimeSpan? RetryAfter { get; }
    }
}
