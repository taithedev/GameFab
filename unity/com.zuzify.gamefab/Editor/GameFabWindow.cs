using UnityEditor;
using UnityEngine;

namespace GameFab.Editor
{
    internal sealed class GameFabWindow : EditorWindow
    {
        private GameFabPanel panel;

        [MenuItem("Window/GameFab")]
        private static void Open() => GetWindow<GameFabWindow>("GameFab").minSize = new Vector2(380, 280);

        private void OnEnable() => panel = new GameFabPanel(Repaint);

        private void OnDisable() => panel.Dispose();

        private void OnGUI()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins)) panel.Draw();
        }
    }
}
