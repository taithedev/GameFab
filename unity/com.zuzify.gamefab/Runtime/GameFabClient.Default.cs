using UnityEngine;

namespace GameFab
{
    public sealed partial class GameFabClient
    {
        private static GameFabClient shared;

        /// <summary>
        /// The client for the title in Project Settings > GameFab. When nothing is set there, its calls fail with
        /// <see cref="GameFabErrorCodes.NotConfigured"/>.
        /// </summary>
        public static GameFabClient Default
        {
            get
            {
                if (shared == null)
                {
                    var settings = GameFabSettings.Load();
                    shared = new GameFabClient(settings != null ? settings.ToOptions() : new GameFabOptions());
                }
                return shared;
            }
        }

        // Statics survive entering Play Mode when domain reload is off, and the settings may have changed since.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => shared = null;
    }
}
