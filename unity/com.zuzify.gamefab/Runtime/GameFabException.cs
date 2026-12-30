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
        /// <summary>
        /// With HTTP status 0, the title ID, environment or API address is missing or not valid, and nothing was
        /// sent. With status 501, the service lacks something that the call needs, such as a way to send email.
        /// </summary>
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
        /// <summary>The email address, username or password is wrong.</summary>
        public const string InvalidCredentials = "InvalidCredentials";
        /// <summary>The player is not signed in, or must sign in again.</summary>
        public const string SessionEnded = "SessionEnded";
        /// <summary>No player has this sign-in, and creating one was not asked for.</summary>
        public const string AccountNotFound = "AccountNotFound";
        /// <summary>The developer does not let games create players.</summary>
        public const string PlayerCreationDisabled = "PlayerCreationDisabled";
        /// <summary>Another player has this email address.</summary>
        public const string EmailTaken = "EmailTaken";
        /// <summary>Another player has this username.</summary>
        public const string UsernameTaken = "UsernameTaken";
        /// <summary>Another player has this display name, and the title wants them to be unique.</summary>
        public const string DisplayNameTaken = "DisplayNameTaken";
        /// <summary>The player is banned. See <see cref="GameFabException.Ban"/>.</summary>
        public const string AccountBanned = "AccountBanned";
        /// <summary>The player's network address is banned. See <see cref="GameFabException.Ban"/>.</summary>
        public const string AddressBanned = "AddressBanned";
        /// <summary>Another player has this sign-in. Linking with force takes it from them.</summary>
        public const string IdentityAlreadyLinked = "IdentityAlreadyLinked";
        /// <summary>This player has a password already.</summary>
        public const string AccountAlreadyLinked = "AccountAlreadyLinked";
        /// <summary>This player does not have the sign-in that should be removed.</summary>
        public const string IdentityNotLinked = "IdentityNotLinked";
        /// <summary>It is the player's only way to sign in, so it cannot be removed.</summary>
        public const string LastIdentity = "LastIdentity";
        /// <summary>The code from the email is wrong or too old.</summary>
        public const string InvalidCode = "InvalidCode";
        /// <summary>There is no such item, or it is not for sale now.</summary>
        public const string ItemNotFound = "ItemNotFound";
        /// <summary>There is no such store.</summary>
        public const string StoreNotFound = "StoreNotFound";
        /// <summary>The player cannot pay the price.</summary>
        public const string InsufficientFunds = "InsufficientFunds";
        /// <summary>The player has fewer units than the call needs.</summary>
        public const string ItemNotOwned = "ItemNotOwned";
        /// <summary>The price has changed. Read the item again and show the player the new one.</summary>
        public const string WrongPrice = "WrongPrice";
        /// <summary>The title does not let games make this change to an inventory.</summary>
        public const string PlayerOperationDisabled = "PlayerOperationDisabled";
        /// <summary>Someone else, such as another device, saved first. Read again and decide what to keep.</summary>
        public const string Conflict = "Conflict";
        /// <summary>A value is larger than the title allows.</summary>
        public const string DataTooLarge = "DataTooLarge";
        /// <summary>There are more keys than the title allows.</summary>
        public const string TooManyKeys = "TooManyKeys";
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
            GameFabBan ban = null,
            Exception inner = null)
            : base(message, inner)
        {
            Code = code;
            HttpStatus = httpStatus;
            RequestId = requestId;
            Fields = fields ?? NoFields;
            RetryAfter = retryAfter;
            Ban = ban;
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

        /// <summary>The ban, when the player or their network address is banned. Otherwise null.</summary>
        public GameFabBan Ban { get; }
    }

    /// <summary>Why and until when a player may not play.</summary>
    public sealed class GameFabBan
    {
        internal GameFabBan(string reason, DateTimeOffset? expiresAt)
        {
            Reason = reason;
            ExpiresAt = expiresAt;
        }

        /// <summary>The reason that a moderator gave, or null.</summary>
        public string Reason { get; }

        /// <summary>When the ban ends. Null when it is permanent.</summary>
        public DateTimeOffset? ExpiresAt { get; }
    }
}
