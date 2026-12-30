using System;
using System.Threading.Tasks;

namespace GameFab
{
    /// <summary>For code that uses callbacks instead of <c>await</c>.</summary>
    public static class GameFabCallbacks
    {
        /// <summary>Runs one of two callbacks when the call ends. Neither runs when it was cancelled.</summary>
        /// <param name="call">A call, such as <c>client.LoginAsGuestAsync()</c>.</param>
        /// <param name="succeeded">Receives the result.</param>
        /// <param name="failed">Receives the reason when the call did not succeed.</param>
        public static async void WithCallbacks<T>(
            this Task<T> call, Action<T> succeeded, Action<GameFabException> failed)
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

        /// <summary>Runs one of two callbacks when a call without a result ends.</summary>
        /// <param name="call">A call, such as <c>client.LogoutAsync()</c>.</param>
        /// <param name="succeeded">Runs when it succeeded.</param>
        /// <param name="failed">Receives the reason when it did not.</param>
        public static void WithCallbacks(this Task call, Action succeeded, Action<GameFabException> failed)
        {
            async Task<bool> Finish()
            {
                await call;
                return true;
            }
            Finish().WithCallbacks(_ => succeeded?.Invoke(), failed);
        }
    }
}
