# GameFab for Unity

Connects a Unity game to its GameFab title. For Unity 2022.3 LTS and later.

## Status

This is an early version. It has project settings, a connection test, player sign-in and profiles, saved player data, title configuration, news, the item catalog with purchases, and custom events. The other services are added here as the GameFab API gains them.

- GameFab's permanent API address is not decided yet, so the package does not fill it in. Ask the GameFab team for the current one, and expect to change it before you publish a game.
- WebGL is not supported yet, because the API does not accept calls from web pages.

## Install

You need [Git](https://git-scm.com/downloads) on your computer.

1. In Unity, open **Window > Package Manager**.
2. Choose **+ > Add package from git URL** (in Unity 6, **Install package from git URL**).
3. Paste this address:

       https://github.com/taithedev/GameFab.git?path=/unity/com.zuzify.gamefab

Unity keeps the version it installed. To update, add the same address again.

## Set up

1. Open **Edit > Project Settings > GameFab** and choose **Create settings**.
2. Enter your title ID, the environment and the API address.
3. Choose **Test connection**.

The settings are saved in `Assets/GameFab/Resources` and go into your builds. They hold nothing secret. Never put a GameFab secret key (`gfs_...`) in a game, because players can read everything in a build.

## Call GameFab

```csharp
using GameFab;

GameFabClient gameFab = GameFabClient.Default;
try
{
    // Continue the last sign-in, or sign in as a guest.
    if (!await gameFab.ResumeSessionAsync()) await gameFab.LoginAsGuestAsync();

    PlayerProfile profile = await gameFab.UpdateProfileAsync(new UpdateProfileRequest { DisplayName = "Ann" });
    Debug.Log($"{profile.DisplayName} is {gameFab.PlayerId}");
}
catch (GameFabException error)
{
    Debug.LogError($"{error.Code}: {error.Message}");
}
```

With callbacks instead:

```csharp
GameFabClient.Default.LoginAsGuestAsync().WithCallbacks(
    login => Debug.Log(login.PlayerId),
    error => Debug.LogError(error.Message));
```

- Make calls from Unity's main thread. Results arrive there too.
- Every method takes a `CancellationToken`.
- A call that only reads is tried again after a lost connection or when the service is busy.
- `GameFabException.Code` is one of `GameFabErrorCodes`. Include `RequestId` when you report a problem.
- To use another title or environment in code, create `new GameFabClient(new GameFabOptions { ... })`.

## Sign players in

| Method | For |
|---|---|
| `LoginAsGuestAsync` | Playing at once, without an account |
| `RegisterPlayerAsync`, `LoginWithEmailAsync`, `LoginWithUsernameAsync` | Accounts with a password |
| `LoginWithCustomIdAsync` | An ID that your game chooses. Anyone who knows it can sign in with it |
| `ResumeSessionAsync` | Continuing the last sign-in when the game starts |
| `AddUsernamePasswordAsync` | Giving a guest a password, so they can play on another device |
| `LinkGuestAsync`, `LinkCustomIdAsync` and their `Unlink` versions | Adding and removing ways to sign in to one player |
| `ChangePasswordAsync`, `SendAccountRecoveryEmailAsync`, `ResetPasswordAsync` | Passwords |
| `SendEmailVerificationAsync`, `VerifyEmailAsync` | Proving an email address |
| `LogoutAsync` | Signing out here, or on every device |

- A session is renewed by itself. The `SessionEnded` event says when the player has to sign in again.
- A guest exists only on the device. If the game's data is removed, that player cannot be reached again, unless they added another way to sign in.
- `forceLink` takes a sign-in away from the player who had it. Ask before you use it.
- A banned player's calls fail with `AccountBanned` or `AddressBanned`. `error.Ban` has the reason and the end, which is null for a permanent ban.
- `ReportPlayerAsync` tells your moderators about another player.
- Emails need a mail service on the GameFab server. Until it has one, those calls fail with `NotConfigured` and HTTP status 501.
- Sign-ins are kept in PlayerPrefs, which are **not encrypted**. To use the Keychain or another secure store, implement `IGameFabStorage` and pass it to `new GameFabClient(...)`.
- Each sign-in sends the platform, the device model and the game's version. GameFab keeps them in the player's login history, so mention them in your privacy policy.
- Platform sign-ins such as Steam or Meta are not available yet.

## Save progress

```csharp
PlayerData saved = await gameFab.GetPlayerDataAsync();
await gameFab.UpdatePlayerDataAsync(
    new Dictionary<string, string> { ["progress"] = json },
    expectedDataVersion: saved.DataVersion);
```

With `expectedDataVersion`, the call fails with `Conflict` if another device has saved since, so nothing is overwritten unseen. Players can change what their own game saves. For values they must not change, use read-only data, which only your servers can write.

## Sell items

```csharp
CatalogItem potion = await gameFab.GetItemByFriendlyIdAsync("potion");
var purchase = new PurchaseRequest(potion.Id, potion.PriceOptions.Prices[0]);
await gameFab.PurchaseItemAsync(purchase);
InventoryPage inventory = await gameFab.GetInventoryItemsAsync();
```

- Make one `PurchaseRequest` for each time the player decides to buy. If the call fails without a clear answer, send the same object again: it is never paid twice. `SubtractRequest` works the same way.
- Games can buy and use up items. A title has to allow anything else in its economy settings.
- These purchases use the player's in-game currency. Buying with real money is not available yet.

## More calls

| Method | What it does |
|---|---|
| `GetTitleDataAsync` | Reads your configuration, with overrides for this player |
| `GetTitleNewsAsync`, `GetMessageOfTheDayAsync` | Reads your announcements |
| `SearchItemsAsync`, `GetItemsAsync` | Finds items and what a store sells |
| `GetTransactionHistoryAsync` | Lists what the player got and spent |
| `WritePlayerEventAsync` | Writes an event of your own |
| `GetServerTimeAsync` | Gets a time that players cannot change |

The **Quick start** sample in the Package Manager shows this in a scene.
