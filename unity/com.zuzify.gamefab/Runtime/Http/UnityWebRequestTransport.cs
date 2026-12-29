using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace GameFab.Http
{
    /// <summary>Sends requests with Unity's own networking. Call it from Unity's main thread.</summary>
    public sealed class UnityWebRequestTransport : IGameFabTransport
    {
        /// <inheritdoc/>
        public async Task<GameFabHttpResponse> SendAsync(
            GameFabHttpRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using (var web = new UnityWebRequest(request.Address, UnityWebRequest.kHttpVerbPOST))
            {
                web.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(request.Body));
                web.downloadHandler = new DownloadHandlerBuffer();
                web.timeout = request.TimeoutSeconds;
                web.redirectLimit = 0;
                web.SetRequestHeader("Content-Type", "application/json");
                web.SetRequestHeader("Accept", "application/json");
                foreach (var header in request.Headers) web.SetRequestHeader(header.Key, header.Value);

                var finished = new TaskCompletionSource<bool>();
                web.SendWebRequest().completed += _ => finished.TrySetResult(true);

                // Abort works only on the main thread, but a token can be cancelled from any thread.
                var mainThread = SynchronizationContext.Current;
                var done = false;
                void Abort()
                {
                    if (!done) web.Abort();
                }
                using (cancellationToken.Register(() =>
                {
                    if (mainThread == null || mainThread == SynchronizationContext.Current) Abort();
                    else mainThread.Post(_ => Abort(), null);
                }))
                {
                    try
                    {
                        await finished.Task;
                    }
                    finally
                    {
                        done = true;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                // A refused redirect has a status and must not be mistaken for a lost connection.
                if (web.responseCode == 0 || web.result == UnityWebRequest.Result.DataProcessingError
                    || (web.result == UnityWebRequest.Result.ConnectionError && !IsRedirect(web.responseCode)))
                {
                    throw new GameFabTransportException(
                        web.error ?? "The connection failed.", web.error == "Request timeout");
                }
                return new GameFabHttpResponse
                {
                    Status = (int)web.responseCode,
                    Body = web.downloadHandler.text,
                    RetryAfter = web.GetResponseHeader("Retry-After"),
                };
            }
        }

        private static bool IsRedirect(long status) => status >= 300 && status < 400;
    }
}
