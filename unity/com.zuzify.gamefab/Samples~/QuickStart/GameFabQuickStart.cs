using System;
using System.Threading;
using GameFab;
using UnityEngine;

/// <summary>Add this to an object in a scene, then press Play. The answer appears in the Console.</summary>
public sealed class GameFabQuickStart : MonoBehaviour
{
    private readonly CancellationTokenSource closing = new CancellationTokenSource();

    private async void Start()
    {
        try
        {
            var title = await GameFabClient.Default.GetTitleInfoAsync(closing.Token);
            Debug.Log($"Connected to {title.Name} ({title.Environment}). Server time: {title.ServerTime:u}");
        }
        catch (GameFabException error)
        {
            Debug.LogError($"GameFab: {error.Message} ({error.Code}, request {error.RequestId})");
        }
        catch (OperationCanceledException)
        {
            // The object was destroyed before the answer came.
        }
    }

    private void OnDestroy()
    {
        closing.Cancel();
        closing.Dispose();
    }
}
