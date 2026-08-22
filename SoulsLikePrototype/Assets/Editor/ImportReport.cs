using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>Diagnostic helper: reports how the imported Quaternius knight FBX looks
    /// to Unity (rig type + sub-assets). Not part of gameplay.</summary>
    public static class ImportReport
    {
        [MenuItem("SoulsLike/Report Knight Import")]
        public static void Run()
        {
            string path = "Assets/Import/QuaterniusKnight/FBX/KnightCharacter.fbx";
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning("REPORT importer is null for " + path);
                return;
            }
            Debug.Log("REPORT rig=" + importer.animationType + " clips=" + importer.clipAnimations.Length);

            Object[] subs = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object o in subs)
                Debug.Log("REPORT sub " + o.name + " " + o.GetType().Name);
        }

        [MenuItem("SoulsLike/Dump Knight Bones")]
        public static void DumpBones()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Import/QuaterniusKnight/FBX/KnightCharacter.fbx");
            if (model == null)
            {
                Debug.LogWarning("REPORT knight model null");
                return;
            }
            Color c = GUI.color;
            Debug.Log("REPORT BONES count=" + model.GetComponentsInChildren<Transform>(true).Length);
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                Debug.Log("REPORT BONE " + t.name + " parent=" + (t.parent != null ? t.parent.name : "-") + " pos=" + t.localPosition);
            GUI.color = c;
        }
    }
}