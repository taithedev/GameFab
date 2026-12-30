using System;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace GameFab
{
    /// <summary>The credentials of a signed-in player. They are not shown to the game.</summary>
    [Preserve]
    internal class Session
    {
        [Preserve, JsonConstructor]
        internal Session()
        {
        }

        [Preserve, JsonProperty("playerId", Required = Required.Always)]
        internal string PlayerId { get; private set; }

        [Preserve, JsonProperty("accessToken", Required = Required.Always)]
        internal string AccessToken { get; private set; }

        [Preserve, JsonProperty("refreshToken", Required = Required.Always)]
        internal string RefreshToken { get; private set; }
    }

    /// <summary>What a sign-in answers.</summary>
    [Preserve]
    internal sealed class SignInAnswer : Session
    {
        [Preserve, JsonConstructor]
        internal SignInAnswer()
        {
        }

        [Preserve, JsonProperty("newlyCreated", Required = Required.Always)]
        internal bool NewlyCreated { get; private set; }

        [Preserve, JsonProperty("previousLoginAt")]
        internal DateTimeOffset? PreviousLoginAt { get; private set; }
    }

    /// <summary>A sign-in that succeeded.</summary>
    public sealed class LoginResult
    {
        internal LoginResult(string playerId, bool newlyCreated, DateTimeOffset? previousLoginAt)
        {
            PlayerId = playerId;
            NewlyCreated = newlyCreated;
            PreviousLoginAt = previousLoginAt;
        }

        /// <summary>The player's GameFab ID in this environment.</summary>
        public string PlayerId { get; }

        /// <summary>True when this sign-in created the player.</summary>
        public bool NewlyCreated { get; }

        /// <summary>When the player last signed in before this. Null for a new player.</summary>
        public DateTimeOffset? PreviousLoginAt { get; }
    }
}
