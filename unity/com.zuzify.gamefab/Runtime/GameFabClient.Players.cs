using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    public sealed partial class GameFabClient
    {
        private const string GuestKey = "guestKey";
        private const string RefreshToken = "refreshToken";

        private readonly IGameFabStorage storage;
        private readonly string storagePrefix;
        private Session session;
        private Task refreshing;

        /// <summary>True while a player is signed in on this client.</summary>
        public bool IsSignedIn => session != null;

        /// <summary>The signed-in player's ID, or null.</summary>
        public string PlayerId => session?.PlayerId;

        /// <summary>
        /// Runs when the service has ended the player's session, for example after 30 days without playing. Show the
        /// sign-in screen. It does not run after <see cref="LogoutAsync"/>.
        /// </summary>
        public event Action SessionEnded;

        /// <summary>
        /// Continues the sign-in from the last time the game ran. Call it when the game starts.
        /// </summary>
        /// <returns>False when the player has to sign in.</returns>
        /// <exception cref="GameFabException">
        /// The service could not be asked. The sign-in is kept, so try again later.
        /// </exception>
        public async Task<bool> ResumeSessionAsync(CancellationToken cancellationToken = default)
        {
            if (session != null) return true;
            var refreshToken = storage.Read(storagePrefix + RefreshToken);
            if (refreshToken == null) return false;
            try
            {
                var resumed = await RequestRefreshAsync(refreshToken, cancellationToken);
                // The player may have signed in while the answer was on its way.
                if (session == null) Keep(resumed);
                return true;
            }
            catch (GameFabException error) when (error.Code == GameFabErrorCodes.SessionEnded)
            {
                if (session != null) return true;
                storage.Delete(storagePrefix + RefreshToken);
                return false;
            }
        }

        /// <summary>
        /// Signs in without an account. The first call on a device makes a random secret and keeps it, and later
        /// calls sign in the same player. If the game's data is removed, the player cannot be reached this way again.
        /// </summary>
        /// <param name="createAccount">False to fail with AccountNotFound instead of creating a player.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<LoginResult> LoginAsGuestAsync(
            bool createAccount = true, CancellationToken cancellationToken = default)
        {
            return SignInAsync(
                "Client/LoginAsGuest",
                new JObject { ["guestKey"] = DeviceGuestKey(), ["createAccount"] = createAccount },
                Repeat.Safely, cancellationToken);
        }

        private string DeviceGuestKey()
        {
            var key = storage.Read(storagePrefix + GuestKey);
            if (key != null) return key;
            key = NewGuestKey();
            // Saved before it is sent: a player whose key was lost could never be reached again.
            storage.Write(storagePrefix + GuestKey, key);
            return key;
        }

        /// <summary>
        /// Forgets this device's guest secret, so that the next guest sign-in creates a new player. A guest without
        /// another way to sign in is lost for good.
        /// </summary>
        public void ForgetGuest() => storage.Delete(storagePrefix + GuestKey);

        /// <summary>
        /// Signs in with an ID that the game chose. Anyone who knows the ID can sign in with it, so it must be hard
        /// to guess.
        /// </summary>
        /// <param name="customId">The ID, 1 to 100 characters.</param>
        /// <param name="createAccount">True to create the player when there is none yet.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<LoginResult> LoginWithCustomIdAsync(
            string customId, bool createAccount = false, CancellationToken cancellationToken = default) =>
            SignInAsync(
                "Client/LoginWithCustomID",
                new JObject { ["customId"] = customId, ["createAccount"] = createAccount },
                Repeat.Safely, cancellationToken);

        /// <summary>Signs in with an email address and a password.</summary>
        public Task<LoginResult> LoginWithEmailAsync(
            string email, string password, CancellationToken cancellationToken = default) =>
            SignInAsync(
                "Client/LoginWithEmailAddress",
                new JObject { ["email"] = email, ["password"] = password },
                Repeat.Safely, cancellationToken);

        /// <summary>Signs in with a username and a password.</summary>
        public Task<LoginResult> LoginWithUsernameAsync(
            string username, string password, CancellationToken cancellationToken = default) =>
            SignInAsync(
                "Client/LoginWithUsername",
                new JObject { ["username"] = username, ["password"] = password },
                Repeat.Safely, cancellationToken);

        /// <summary>Creates a player with a password, and signs in.</summary>
        /// <exception cref="GameFabException">
        /// The call did not succeed. After a lost connection the player may exist, so offer to sign in as well.
        /// </exception>
        public Task<LoginResult> RegisterPlayerAsync(
            RegisterPlayerRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var input = new JObject { ["password"] = request.Password };
            if (!string.IsNullOrEmpty(request.Email)) input["email"] = request.Email;
            if (!string.IsNullOrEmpty(request.Username)) input["username"] = request.Username;
            if (!string.IsNullOrEmpty(request.DisplayName)) input["displayName"] = request.DisplayName;
            return SignInAsync("Client/RegisterPlayer", input, Repeat.Never, cancellationToken);
        }

        /// <summary>
        /// Signs the player out on this device. The guest secret is kept, so a guest can come back.
        /// </summary>
        /// <param name="everywhere">True to end the player's sessions on all devices.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        /// <exception cref="GameFabException">
        /// The service could not be told. The player is signed out on this device all the same.
        /// </exception>
        public async Task LogoutAsync(bool everywhere = false, CancellationToken cancellationToken = default)
        {
            var leaving = session;
            if (leaving == null)
            {
                storage.Delete(storagePrefix + RefreshToken);
                return;
            }
            try
            {
                await AsPlayerAsync<JObject>(
                    "Client/Logout", new JObject { ["everywhere"] = everywhere }, Repeat.WithKey, cancellationToken,
                    announceEnd: false);
            }
            catch (GameFabException error) when (
                error.Code == GameFabErrorCodes.SessionEnded || error.Code == GameFabErrorCodes.Unauthenticated)
            {
                // It had ended already.
            }
            finally
            {
                if (session != null && session.PlayerId == leaving.PlayerId) Forget();
            }
        }

        /// <summary>Gets the signed-in player's own account, with the ways to sign in to it.</summary>
        public Task<PlayerAccount> GetAccountInfoAsync(CancellationToken cancellationToken = default) =>
            AsPlayerAsync<PlayerAccount>("Client/GetAccountInfo", new JObject(), Repeat.Safely, cancellationToken);

        /// <summary>Gets a profile. The title decides what players see of each other.</summary>
        /// <param name="playerId">The player, or null for the signed-in one.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<PlayerProfile> GetPlayerProfileAsync(
            string playerId = null, CancellationToken cancellationToken = default)
        {
            var input = new JObject();
            if (playerId != null) input["playerId"] = playerId;
            return AsPlayerAsync<PlayerProfile>("Client/GetPlayerProfile", input, Repeat.Safely, cancellationToken);
        }

        /// <summary>Changes the signed-in player's profile.</summary>
        public Task<PlayerProfile> UpdateProfileAsync(
            UpdateProfileRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var input = new JObject();
            void Add(string name, string value)
            {
                if (value != null) input[name] = value.Length == 0 ? JValue.CreateNull() : new JValue(value);
            }
            Add("displayName", request.DisplayName);
            Add("avatarUrl", request.AvatarUrl);
            Add("language", request.Language);
            return AsPlayerAsync<PlayerProfile>("Client/UpdateProfile", input, Repeat.WithKey, cancellationToken);
        }

        private async Task<LoginResult> SignInAsync(
            string operation, JObject input, Repeat repeat, CancellationToken cancellationToken)
        {
            input["device"] = DeviceInfo.Read();
            var answer = await Caller.CallAsync<SignInAnswer>(operation, input, null, repeat, cancellationToken);
            Keep(answer);
            return new LoginResult(answer.PlayerId, answer.NewlyCreated, answer.PreviousLoginAt);
        }

        /// <summary>Calls an operation for the signed-in player, with a new access token when the old one ran out.</summary>
        private async Task<T> AsPlayerAsync<T>(
            string operation, JObject input, Repeat repeat, CancellationToken cancellationToken,
            bool announceEnd = true)
        {
            var used = session ?? throw new GameFabException(
                GameFabErrorCodes.SessionEnded, "No player is signed in.");
            try
            {
                return await Caller.CallAsync<T>(operation, input, used.AccessToken, repeat, cancellationToken);
            }
            catch (GameFabException error) when (error.Code == GameFabErrorCodes.Unauthenticated)
            {
                // Refused before it did anything, so it can be sent again.
            }

            // Another call may have refreshed already. A different player must not receive this call.
            if (session == used) await RefreshAsync(announceEnd, cancellationToken);
            if (session == null || session.PlayerId != used.PlayerId)
                throw new GameFabException(GameFabErrorCodes.SessionEnded, "The player is no longer signed in.");
            return await Caller.CallAsync<T>(operation, input, session.AccessToken, repeat, cancellationToken);
        }

        /// <summary>Joins the refresh that is running, or starts one. Two at once would end the session.</summary>
        private async Task RefreshAsync(bool announceEnd, CancellationToken cancellationToken)
        {
            if (refreshing == null) refreshing = RefreshNowAsync(announceEnd);
            var shared = refreshing;
            // Only this caller stops waiting when its token is cancelled. The others still need the answer.
            var stopped = new TaskCompletionSource<bool>();
            using (cancellationToken.Register(() => stopped.TrySetResult(true)))
            {
                await Task.WhenAny(shared, stopped.Task);
            }
            cancellationToken.ThrowIfCancellationRequested();
            await shared;
        }

        private async Task RefreshNowAsync(bool announceEnd)
        {
            // Lets the caller store this task before it can finish.
            await Task.Yield();
            var old = session;
            try
            {
                if (old == null) return;
                var fresh = await RequestRefreshAsync(old.RefreshToken, CancellationToken.None);
                if (session == old) Keep(fresh);
            }
            catch (GameFabException error) when (error.Code == GameFabErrorCodes.SessionEnded)
            {
                if (session == old)
                {
                    Forget();
                    if (announceEnd) SessionEnded?.Invoke();
                }
                throw;
            }
            finally
            {
                refreshing = null;
            }
        }

        private Task<Session> RequestRefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
            Caller.CallAsync<Session>(
                "Client/RefreshSession", new JObject { [RefreshToken] = refreshToken }, null, Repeat.Safely,
                cancellationToken);

        // Saved before the new access token is used, because that is when the old refresh token stops working.
        private void Keep(Session value)
        {
            storage.Write(storagePrefix + RefreshToken, value.RefreshToken);
            session = value;
        }

        private void Forget()
        {
            storage.Delete(storagePrefix + RefreshToken);
            session = null;
        }

        private static string NewGuestKey()
        {
            var bytes = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            var text = new StringBuilder(64);
            foreach (var value in bytes) text.Append(value.ToString("x2"));
            return text.ToString();
        }
    }
}
