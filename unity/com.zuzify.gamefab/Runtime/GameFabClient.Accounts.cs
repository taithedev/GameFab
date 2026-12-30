using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    // Ways to sign in to one player, passwords, email codes and reports.
    public sealed partial class GameFabClient
    {
        /// <summary>
        /// Lets this device sign in to the player with <see cref="LoginAsGuestAsync"/>, for example after they
        /// signed in with an email address.
        /// </summary>
        /// <param name="forceLink">
        /// True to take this device's guest sign-in from another player. That player may then be out of reach for
        /// good, so ask first.
        /// </param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task LinkGuestAsync(bool forceLink = false, CancellationToken cancellationToken = default) =>
            ChangeAsync(
                "Client/LinkGuest",
                new JObject { ["guestKey"] = DeviceGuestKey(), ["forceLink"] = forceLink }, cancellationToken);

        /// <summary>Removes guest sign-in from the player, on every device.</summary>
        public Task UnlinkGuestAsync(CancellationToken cancellationToken = default) =>
            ChangeAsync("Client/UnlinkGuest", new JObject(), cancellationToken);

        /// <summary>Adds a custom ID to the player.</summary>
        /// <param name="customId">The ID, 1 to 100 characters.</param>
        /// <param name="forceLink">True to take the ID from another player. Ask first.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task LinkCustomIdAsync(
            string customId, bool forceLink = false, CancellationToken cancellationToken = default) =>
            ChangeAsync(
                "Client/LinkCustomID",
                new JObject { ["customId"] = customId, ["forceLink"] = forceLink }, cancellationToken);

        /// <summary>Removes a custom ID from the player.</summary>
        /// <param name="customId">The ID, or null for the one used last.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task UnlinkCustomIdAsync(string customId = null, CancellationToken cancellationToken = default)
        {
            var input = new JObject();
            if (customId != null) input["customId"] = customId;
            return ChangeAsync("Client/UnlinkCustomID", input, cancellationToken);
        }

        /// <summary>
        /// Gives a player without a password one, with an email address, a username or both. This is how a guest
        /// keeps their progress on another device.
        /// </summary>
        public Task AddUsernamePasswordAsync(
            string password, string email = null, string username = null,
            CancellationToken cancellationToken = default)
        {
            var input = new JObject { ["password"] = password };
            if (!string.IsNullOrEmpty(email)) input["email"] = email;
            if (!string.IsNullOrEmpty(username)) input["username"] = username;
            return ChangeAsync("Client/AddUsernamePassword", input, cancellationToken);
        }

        /// <summary>Changes the password, and signs the player out on their other devices.</summary>
        public Task ChangePasswordAsync(
            string currentPassword, string newPassword, CancellationToken cancellationToken = default) =>
            ChangeAsync(
                "Client/ChangePassword",
                new JObject { ["currentPassword"] = currentPassword, ["newPassword"] = newPassword },
                cancellationToken);

        /// <summary>Emails the signed-in player a code of 6 digits, for <see cref="VerifyEmailAsync"/>.</summary>
        public Task SendEmailVerificationAsync(CancellationToken cancellationToken = default) =>
            ChangeAsync("Client/SendEmailVerification", new JObject(), cancellationToken);

        /// <summary>Confirms the signed-in player's email address with the code from the email.</summary>
        public Task VerifyEmailAsync(string code, CancellationToken cancellationToken = default) =>
            ChangeAsync("Client/VerifyEmail", new JObject { ["code"] = code }, cancellationToken);

        /// <summary>
        /// Emails a code of 6 digits, for <see cref="ResetPasswordAsync"/>. It succeeds as well when nobody has the
        /// address, so that nobody can find out who plays.
        /// </summary>
        public Task SendAccountRecoveryEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Caller.CallAsync<JObject>(
                "Client/SendAccountRecoveryEmail", new JObject { ["email"] = email }, null, Repeat.Never,
                cancellationToken);

        /// <summary>
        /// Sets a new password with the code from the email, and ends every session of the player. Sign in
        /// afterwards.
        /// </summary>
        public Task ResetPasswordAsync(
            string email, string code, string newPassword, CancellationToken cancellationToken = default) =>
            Caller.CallAsync<JObject>(
                "Client/ResetPassword",
                new JObject { ["email"] = email, ["code"] = code, ["newPassword"] = newPassword }, null,
                Repeat.Never, cancellationToken);

        /// <summary>Reports another player to the title's moderators.</summary>
        /// <param name="playerId">The player to report.</param>
        /// <param name="comment">What happened, or null.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        /// <returns>How many more reports the signed-in player can make today.</returns>
        public async Task<int> ReportPlayerAsync(
            string playerId, string comment = null, CancellationToken cancellationToken = default)
        {
            var input = new JObject { ["reporteeId"] = playerId };
            if (!string.IsNullOrEmpty(comment)) input["comment"] = comment;
            var answer = await AsPlayerAsync<ReportAnswer>(
                "Client/ReportPlayer", input, Repeat.WithKey, cancellationToken);
            return answer.SubmissionsRemaining;
        }

        private Task ChangeAsync(string operation, JObject input, CancellationToken cancellationToken) =>
            AsPlayerAsync<JObject>(operation, input, Repeat.WithKey, cancellationToken);
    }
}
