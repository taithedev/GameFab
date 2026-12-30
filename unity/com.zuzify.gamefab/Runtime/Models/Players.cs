using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine.Scripting;

namespace GameFab
{
    /// <summary>A new player. Give an email address, a username or both.</summary>
    public sealed class RegisterPlayerRequest
    {
        /// <summary>The email address, or null.</summary>
        public string Email { get; set; }
        /// <summary>3 to 30 letters, digits, dots, hyphens and underscores, or null.</summary>
        public string Username { get; set; }
        /// <summary>8 to 100 characters.</summary>
        public string Password { get; set; }
        /// <summary>The name that other players see, 3 to 25 characters, or null.</summary>
        public string DisplayName { get; set; }
    }

    /// <summary>Changes to a profile. Null leaves a field as it is, and empty text clears it.</summary>
    public sealed class UpdateProfileRequest
    {
        /// <summary>The name that other players see, 3 to 25 characters.</summary>
        public string DisplayName { get; set; }
        /// <summary>The HTTPS address of a picture.</summary>
        public string AvatarUrl { get; set; }
        /// <summary>A language tag such as <c>en</c> or <c>pt-BR</c>.</summary>
        public string Language { get; set; }
    }

    /// <summary>A player as shown to a player. A field is null when it is not set or the title hides it.</summary>
    [Preserve]
    public sealed class PlayerProfile
    {
        [Preserve, JsonConstructor]
        internal PlayerProfile()
        {
        }

        /// <summary>The player's ID.</summary>
        [Preserve, JsonProperty("playerId", Required = Required.Always)]
        public string PlayerId { get; private set; }

        /// <summary>The name that other players see.</summary>
        [Preserve, JsonProperty("displayName")]
        public string DisplayName { get; private set; }

        /// <summary>The address of the player's picture.</summary>
        [Preserve, JsonProperty("avatarUrl")]
        public string AvatarUrl { get; private set; }

        /// <summary>The player's language tag.</summary>
        [Preserve, JsonProperty("language")]
        public string Language { get; private set; }

        /// <summary>When the player was created.</summary>
        [Preserve, JsonProperty("createdAt")]
        public DateTimeOffset? CreatedAt { get; private set; }

        /// <summary>When the player last signed in.</summary>
        [Preserve, JsonProperty("lastLoginAt")]
        public DateTimeOffset? LastLoginAt { get; private set; }
    }

    /// <summary>The signed-in player's own account.</summary>
    [Preserve]
    public sealed class PlayerAccount
    {
        [Preserve, JsonConstructor]
        internal PlayerAccount()
        {
        }

        /// <summary>The player's ID.</summary>
        [Preserve, JsonProperty("playerId", Required = Required.Always)]
        public string PlayerId { get; private set; }

        /// <summary>When the player was created.</summary>
        [Preserve, JsonProperty("createdAt", Required = Required.Always)]
        public DateTimeOffset CreatedAt { get; private set; }

        /// <summary>When the player last signed in.</summary>
        [Preserve, JsonProperty("lastLoginAt")]
        public DateTimeOffset? LastLoginAt { get; private set; }

        /// <summary>The name that other players see, or null.</summary>
        [Preserve, JsonProperty("displayName")]
        public string DisplayName { get; private set; }

        /// <summary>The address of the player's picture, or null.</summary>
        [Preserve, JsonProperty("avatarUrl")]
        public string AvatarUrl { get; private set; }

        /// <summary>The player's language tag, or null.</summary>
        [Preserve, JsonProperty("language")]
        public string Language { get; private set; }

        /// <summary>The email address, or null.</summary>
        [Preserve, JsonProperty("email")]
        public string Email { get; private set; }

        /// <summary>True when the player has proved that the email address is theirs.</summary>
        [Preserve, JsonProperty("emailVerified")]
        public bool EmailVerified { get; private set; }

        /// <summary>The username, or null.</summary>
        [Preserve, JsonProperty("username")]
        public string Username { get; private set; }

        /// <summary>Every way to sign in to this account.</summary>
        [JsonIgnore]
        public IReadOnlyList<PlayerIdentity> Identities => IdentityList;

        // A plain List, because IL2CPP builds may lack the collections that Newtonsoft.Json uses for interfaces.
        [Preserve, JsonProperty("identities", Required = Required.Always)]
        private List<PlayerIdentity> IdentityList { get; set; }
    }

    /// <summary>One way to sign in to an account.</summary>
    [Preserve]
    public sealed class PlayerIdentity
    {
        [Preserve, JsonConstructor]
        internal PlayerIdentity()
        {
        }

        /// <summary>The kind, such as <c>guest</c> or <c>email</c>.</summary>
        [Preserve, JsonProperty("provider", Required = Required.Always)]
        public string Provider { get; private set; }

        /// <summary>The ID at that provider. Null for a guest, whose key is secret.</summary>
        [Preserve, JsonProperty("id")]
        public string Id { get; private set; }

        /// <summary>When it was added.</summary>
        [Preserve, JsonProperty("linkedAt", Required = Required.Always)]
        public DateTimeOffset LinkedAt { get; private set; }
    }

    /// <summary>What a report answers.</summary>
    [Preserve]
    internal sealed class ReportAnswer
    {
        [Preserve, JsonConstructor]
        internal ReportAnswer()
        {
        }

        [Preserve, JsonProperty("submissionsRemaining", Required = Required.Always)]
        internal int SubmissionsRemaining { get; private set; }
    }
}
