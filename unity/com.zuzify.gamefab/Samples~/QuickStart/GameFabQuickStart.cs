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
            var gameFab = GameFabClient.Default;
            if (!await gameFab.ResumeSessionAsync(closing.Token))
                await gameFab.LoginAsGuestAsync(cancellationToken: closing.Token);
            var account = await gameFab.GetAccountInfoAsync(closing.Token);
            Debug.Log($"Signed in as player {account.PlayerId}, created {account.CreatedAt:u}");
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
