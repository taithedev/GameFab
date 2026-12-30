using System;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace GameFab.Editor
{
    /// <summary>The settings form and connection test, shown in Project Settings and in the GameFab window.</summary>
    internal sealed class GameFabPanel : IDisposable
    {
        private const string Folder = "Assets/GameFab/Resources";
        private const string AssetPath = Folder + "/GameFabSettings.asset";

        private readonly Action repaint;
        private SerializedObject settings;
        private CancellationTokenSource test;
        private string message;
        private MessageType messageType;

        internal GameFabPanel(Action repaint)
        {
            this.repaint = repaint;
        }

        public void Dispose()
        {
            StopTest();
            settings?.Dispose();
            settings = null;
        }

        internal void Draw()
        {
            if (settings == null || settings.targetObject == null)
            {
                var asset = GameFabSettings.Load();
                if (asset == null)
                {
                    DrawSetUp();
                    return;
                }
                settings = new SerializedObject(asset);
            }

            settings.Update();
            EditorGUI.BeginChangeCheck();
            Field("titleId", "Title ID", "8 letters and digits, from the GameFab console.");
            Field("environment", "Environment", "production, staging, development, or one that you added.");
            Field("apiAddress", "API address", "The address of the GameFab API. It must use HTTPS.");
            EditorGUILayout.Space();
            Field("timeoutSeconds", "Timeout (seconds)", "How long one attempt may take.");
            Field("maxRetries", "Retries", "How often a call that is safe to repeat is tried again.");
            Field("logCalls", "Log calls",
                "Writes each call's status, time and request ID to the Console, in builds too. Contents are never logged.");
            if (EditorGUI.EndChangeCheck())
            {
                settings.ApplyModifiedProperties();
                StopTest();
                message = null;
            }

            EditorGUILayout.Space();
            var options = ((GameFabSettings)settings.targetObject).ToOptions();
            var problem = options.FindProblem();
            if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            using (new EditorGUI.DisabledScope(problem != null || test != null))
            {
                if (GUILayout.Button(test != null ? "Testing..." : "Test connection", GUILayout.Width(160)))
                    RunTest(options);
            }
            if (message != null) EditorGUILayout.HelpBox(message, messageType);
        }

        private static void DrawSetUp()
        {
            EditorGUILayout.HelpBox("This project has no GameFab settings yet.", MessageType.Info);
            if (!GUILayout.Button("Create settings", GUILayout.Width(160))) return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameFabSettings>(), AssetPath);
            AssetDatabase.SaveAssets();
        }

        private void Field(string property, string label, string tooltip) =>
            EditorGUILayout.PropertyField(settings.FindProperty(property), new GUIContent(label, tooltip));

        private async void RunTest(GameFabOptions options)
        {
            var mine = new CancellationTokenSource();
            test = mine;
            message = null;
            try
            {
                var title = await new GameFabClient(options).GetTitleInfoAsync(mine.Token);
                Show($"Connected to {title.Name} ({title.TitleId}), environment {title.Environment}.", MessageType.Info);
            }
            catch (OperationCanceledException)
            {
                // The settings changed or the window closed.
            }
            catch (GameFabException error)
            {
                var request = error.RequestId == null ? "" : $"\nRequest ID: {error.RequestId}";
                Show($"{error.Message}\nError: {error.Code}{request}", MessageType.Error);
            }
            finally
            {
                if (test == mine) test = null;
                mine.Dispose();
                repaint();
            }
        }

        private void Show(string text, MessageType type)
        {
            message = text;
            messageType = type;
        }

        private void StopTest()
        {
            var running = test;
            test = null;
            running?.Cancel();
        }
    }
}
