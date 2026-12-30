using System;
using System.Text.RegularExpressions;

namespace GameFab
{
    /// <summary>What a <see cref="GameFabClient"/> needs to know to reach a title.</summary>
    public sealed class GameFabOptions
    {
        /// <summary>The environment that is used when none is chosen.</summary>
        public const string DefaultEnvironment = "production";

        /// <summary>The title ID: 8 letters and digits, from the GameFab console.</summary>
        public string TitleId { get; set; } = "";

        /// <summary>The title's environment, such as <c>production</c> or <c>development</c>.</summary>
        public string Environment { get; set; } = DefaultEnvironment;

        /// <summary>The address of the GameFab API. HTTPS, except for an API on this computer.</summary>
        public string ApiAddress { get; set; } = "";

        /// <summary>How long one attempt may take, in seconds.</summary>
        public int TimeoutSeconds { get; set; } = 20;

        /// <summary>How many times a call that is safe to repeat is tried again.</summary>
        public int MaxRetries { get; set; } = 2;

        /// <summary>
        /// Receives one line for each attempt: operation, status, time taken and request ID. It never contains
        /// request or answer contents. Null turns it off.
        /// </summary>
        public Action<string> Log { get; set; }

        /// <summary>Says what is wrong with these options, or returns null when they can be used.</summary>
        public string FindProblem()
        {
            if (string.IsNullOrWhiteSpace(TitleId)) return "The title ID is not set.";
            if (!Regex.IsMatch(TitleId, @"\A[0-9A-Za-z]{8}\z")) return "A title ID is 8 letters and digits.";
            if (!Regex.IsMatch(Environment ?? "", @"\A[a-z][a-z0-9-]{1,30}\z"))
                return "An environment name is 2 to 31 lower-case letters, digits and hyphens.";
            if (string.IsNullOrWhiteSpace(ApiAddress)) return "The API address is not set.";
            if (!Uri.TryCreate(ApiAddress, UriKind.Absolute, out var address)
                || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
                return "The API address is not a web address.";
            if (address.Scheme == Uri.UriSchemeHttp && !address.IsLoopback)
                return "The API address must start with https://.";
            if (address.Query.Length > 0 || address.Fragment.Length > 0 || address.UserInfo.Length > 0)
                return "The API address must not contain a sign-in, a query or a fragment.";
            if (TimeoutSeconds < 1) return "The timeout must be at least 1 second.";
            if (MaxRetries < 0) return "The number of retries cannot be negative.";
            return null;
        }

        internal GameFabOptions Copy() => (GameFabOptions)MemberwiseClone();
    }
}
