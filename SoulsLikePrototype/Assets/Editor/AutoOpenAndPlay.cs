using System;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Souls.EditorTools
{
    /// <summary>
    /// Lets a desktop shortcut launch the project straight into game mode:
    /// double-clicking "SoulsLike - Play Now.lnk" (which passes -soulsPlay to
    /// Unity.exe) opens the arena scene and presses play automatically.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenAndPlay
    {
        static AutoOpenAndPlay()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-soulsPlay")
                {
                    EditorApplication.delayCall += OpenSceneAndPlay;
                    break;
                }
            }
        }

        private static void OpenSceneAndPlay()
        {
            // SessionState survives domain reloads during play mode, so this only runs once.
            if (UnityEditor.SessionState.GetBool("Souls.AutoPlayed", false)) return;
            UnityEditor.SessionState.SetBool("Souls.AutoPlayed", true);

            const string scenePath = "Assets/Scenes/SoulsOverworld.unity";
            if (!System.IO.File.Exists(scenePath))
            {
                UnityEngine.Debug.LogWarning("[SoulsLike] Scene not found: " + scenePath + " - run SoulsLike -> Build Prototype Scene first.");
                return;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
    }
}