using System;
using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;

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
        public GameFabClient(GameFabOptions options, IGameFabTransport transport = null)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            Caller = new Caller(options.Copy(), transport ?? new UnityWebRequestTransport());
        }

        internal Caller Caller { get; }

        /// <summary>
        /// Confirms that the title and environment exist and accept calls from games, and gets the title's name and
        /// the server's time.
        /// </summary>
        /// <exception cref="GameFabException">The call did not succeed.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public Task<TitleInfo> GetTitleInfoAsync(CancellationToken cancellationToken = default) =>
            Caller.ReadAsync<TitleInfo>("Client/GetTitleInfo", new NoInput(), cancellationToken);

        /// <summary>The same as <see cref="GetTitleInfoAsync"/>, for code that uses callbacks.</summary>
        /// <param name="succeeded">Receives the result.</param>
        /// <param name="failed">Receives the reason when the call did not succeed.</param>
        /// <param name="cancellationToken">Stops the call. Neither callback runs after that.</param>
        public void GetTitleInfo(
            Action<TitleInfo> succeeded,
            Action<GameFabException> failed,
            CancellationToken cancellationToken = default) =>
            Report(GetTitleInfoAsync(cancellationToken), succeeded, failed);

        private static async void Report<T>(Task<T> call, Action<T> succeeded, Action<GameFabException> failed)
        {
            T result;
            try
            {
                result = await call;
            }
            catch (GameFabException error)
            {
                failed?.Invoke(error);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            // Outside the try, so that a mistake inside the game's callback is not reported as a failed call.
            succeeded?.Invoke(result);
        }
    }
}
