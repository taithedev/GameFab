using UnityEditor;

namespace GameFab.Editor
{
    internal static class GameFabSettingsProvider
    {
        [SettingsProvider]
        private static SettingsProvider Create()
        {
            GameFabPanel panel = null;
            SettingsProvider provider = null;
            provider = new SettingsProvider("Project/GameFab", SettingsScope.Project)
            {
                label = "GameFab",
                keywords = new[] { "GameFab", "title", "backend", "API" },
                activateHandler = (_, __) => panel = new GameFabPanel(() => provider.Repaint()),
                deactivateHandler = () =>
                {
                    panel?.Dispose();
                    panel = null;
                },
                guiHandler = _ =>
                {
                    EditorGUIUtility.labelWidth = 160;
                    panel?.Draw();
                },
            };
            return provider;
        }
    }
}
