# GameFab for Unity

Connects a Unity game to its GameFab title. For Unity 2022.3 LTS and later.

## Status

This is an early version. It has project settings, a connection test, and one call that reads the title's name and the server time. Player sign-in and the other services are added here as the GameFab API gains them.

- The GameFab API does not have a public address yet, so there is nothing to put in **API address** unless you run the API yourself.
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

try
{
    TitleInfo title = await GameFabClient.Default.GetTitleInfoAsync();
    Debug.Log($"{title.Name}, server time {title.ServerTime}");
}
catch (GameFabException error)
{
    Debug.LogError($"{error.Code}: {error.Message}");
}
```

With callbacks instead:

```csharp
GameFabClient.Default.GetTitleInfo(
    title => Debug.Log(title.Name),
    error => Debug.LogError(error.Message));
```

- Make calls from Unity's main thread. Results arrive there too.
- Every method takes a `CancellationToken`.
- A call that only reads is tried again after a lost connection or when the service is busy.
- `GameFabException.Code` is one of `GameFabErrorCodes`. Include `RequestId` when you report a problem.
- To use another title or environment in code, create `new GameFabClient(new GameFabOptions { ... })`.

The **Quick start** sample in the Package Manager shows this in a scene.
