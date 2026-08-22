using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Opens the prototype scene and runs ~2 seconds of play mode in the background,
    /// counting any logged errors. CLI: Unity -batchmode -nographics
    /// -executeMethod Souls.EditorTools.SmokeTest.Run. Also available under the
    /// SoulsLike -> Run Smoke Test menu item.
    /// </summary>
    public static class SmokeTest
    {
        private const int FramesToRun = 200;
        private static int updateCount;
        private static int errorCount;
        private static bool finished;

        [MenuItem("SoulsLike/Run Smoke Test")]
        public static void RunMenu()
        {
            Run();
        }

        public static void Run()
        {
            updateCount = 0;
            errorCount = 0;
            finished = false;

            Application.logMessageReceived += OnLog;

            // Keep scripts/hooks alive across play mode so the frame counter survives.
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions =
                EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/Scenes/SoulsOverworld.unity", OpenSceneMode.Single);
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void OnLog(string message, string stacktrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception) errorCount++;
        }

        private static void Tick()
        {
            if (finished) return;
            updateCount++;

            if (updateCount >= FramesToRun)
            {
                finished = true;
                EditorApplication.isPlaying = false;

                bool ok = errorCount == 0;
                Debug.Log($"[SMOKE] ran {updateCount} frames, errors={errorCount} -> " + (ok ? "PASS" : "FAIL"));

                EditorApplication.update -= Tick;
                Application.logMessageReceived -= OnLog;

                EditorSettings.enterPlayModeOptionsEnabled = false;

                EditorApplication.Exit(ok ? 0 : 1);
            }
        }
    }
}