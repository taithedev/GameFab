using System;
using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    /// <summary>
    /// Calls GameFab for one title. Use <see cref="Default"/> for the title in Project Settings, or create a client
    /// with other options. Call it from Unity's main thread.
    /// </summary>
    public sealed partial class GameFabClient
    {
        /// <summary>Creates a client. Later changes to <paramref name="options"/> do not affect it.</summary>
        /// <param name="options">The title, environment and address to use.</param>
        /// <param name="transport">What sends the requests. Unity's own networking when left out.</param>
        /// <param name="storage">Where sign-ins are kept between runs. PlayerPrefs when left out.</param>
        public GameFabClient(
            GameFabOptions options, IGameFabTransport transport = null, IGameFabStorage storage = null)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var own = options.Copy();
            Caller = new Caller(own, transport ?? new UnityWebRequestTransport());
            this.storage = storage ?? new PlayerPrefsStorage();
            storagePrefix = $"GameFab.{(own.TitleId ?? "").ToUpperInvariant()}.{own.Environment}.";
        }

        internal Caller Caller { get; }

        /// <summary>
        /// Confirms that the title and environment exist and accept calls from games, and gets the title's name and
        /// the server's time.
        /// </summary>
        /// <exception cref="GameFabException">The call did not succeed.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public Task<TitleInfo> GetTitleInfoAsync(CancellationToken cancellationToken = default) =>
            Caller.CallAsync<TitleInfo>(
                "Client/GetTitleInfo", new JObject(), null, Repeat.Safely, cancellationToken);
    }
}
