using UnityEngine;

namespace GameFab
{
    /// <summary>
    /// The project's GameFab settings, edited in Project Settings > GameFab and included in builds. Nothing here is
    /// secret. Never put a secret key in a game: players can read everything in a build.
    /// </summary>
    public sealed class GameFabSettings : ScriptableObject
    {
        internal const string ResourceName = "GameFabSettings";

        [SerializeField] private string titleId = "";
        [SerializeField] private string environment = GameFabOptions.DefaultEnvironment;
        [SerializeField] private string apiAddress = "";
        [SerializeField, Range(1, 120)] private int timeoutSeconds = 20;
        [SerializeField, Range(0, 5)] private int maxRetries = 2;
        [SerializeField] private bool logCalls;

        /// <summary>Reads the settings, or returns null when the project has none.</summary>
        public static GameFabSettings Load() => Resources.Load<GameFabSettings>(ResourceName);

        /// <summary>These settings as options for a <see cref="GameFabClient"/>.</summary>
        public GameFabOptions ToOptions() => new GameFabOptions
        {
            TitleId = titleId.Trim(),
            Environment = environment.Trim(),
            ApiAddress = apiAddress.Trim(),
            TimeoutSeconds = timeoutSeconds,
            MaxRetries = maxRetries,
            Log = logCalls ? line => Debug.Log(line) : (System.Action<string>)null,
        };
    }
}
