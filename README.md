# GameFab

GameFab is an independent game backend platform by Tai the dev. This repository is the public home of the GameFab SDKs, documentation, examples and release notes.

## Status

GameFab is being rebuilt from the ground up. The first piece here is an early Unity package, which connects a game to its title. Player sign-in and the other services follow as the GameFab API gains them.

## Unity

In Unity's Package Manager, choose **Add package from git URL** and paste:

    https://github.com/taithedev/GameFab.git?path=/unity/com.zuzify.gamefab

See the [package's guide](unity/com.zuzify.gamefab/README.md) for setup, use and current limits.

## Work on the package

With the .NET 8 SDK and Python 3:

    python3 scripts/unity_meta.py --write
    dotnet build tests/GameFab.Editor.Build
    dotnet test tests/GameFab.Sdk.Tests

The first command adds missing `.meta` files. Commit them, and never change the GUID of a published one.

GameFab is not affiliated with Microsoft or PlayFab.
