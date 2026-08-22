using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// One-time glue for the licensed Quaternius "Animated Knight" pack (CC0).
    /// Forces the FBX into a Humanoid rig so its baked clips retarget, then
    /// builds and saves a gameplay AnimatorController next to it. The scene
    /// builder calls GetOrCreateAnimator / LoadKnight / LoadSword to replace
    /// the primitive heroine with real art.
    /// </summary>
    public static class KnightCharacterRig
    {
        public const string KnightPath = "Assets/Import/QuaterniusKnight/FBX/KnightCharacter.fbx";
        public const string SwordPath = "Assets/Import/QuaterniusKnight/FBX/Sword.fbx";
        private const string AnimatorPath = "Assets/Animators/KnightAnimator.controller";

        public static bool HasParameters { get; private set; }

        /// <summary>Switches the model import to Generic so its baked clips bind to its
        /// own (non-humanoid-auto-mappable) armature. True if the asset exists.</summary>
        public static bool PrepareKnightImport()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath) == null) return false;

            ModelImporter imp = AssetImporter.GetAtPath(KnightPath) as ModelImporter;
            if (imp != null && imp.animationType != ModelImporterAnimationType.Generic)
            {
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath) != null;
        }

        public static GameObject LoadKnight()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath);
        }

        public static GameObject LoadSword()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
        }

        private static bool TryGetClip(string namePart, out AnimationClip clip)
        {
            clip = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(KnightPath))
            {
                if (o is AnimationClip c && c.name.Contains(namePart))
                {
                    clip = c;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Rebuilds the knight AnimatorController: states hooked to the baked FBX
        /// clips with gameplay conditions (Speed/Grounded/Rolling/Attacking/Dead).
        /// Deleting + recreating each build keeps it in lockstep with the source.
        /// </summary>
        public static RuntimeAnimatorController GetOrCreateAnimator()
        {
            AssetDatabase.DeleteAsset(AnimatorPath);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(AnimatorPath)));

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("ClipSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Rolling", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attacking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorState idle = AddState(sm, "Idle", "Idle");
            AnimatorState walk = AddState(sm, "Walk", "Walking");
            AnimatorState run  = AddState(sm, "Run", "Run");
            AnimatorState roll = AddState(sm, "Roll", "Roll");
            AnimatorState jump = AddState(sm, "Jump", "Jump");
            AnimatorState atk  = AddState(sm, "Attack", "Run_swordAttack");
            AnimatorState dead = AddState(sm, "Death", "Death");

            roll.writeDefaultValues = true;
            jump.writeDefaultValues = true;
            atk.writeDefaultValues = true;

            AnyTo(sm, dead, 0f, BoolIf("Dead", true));
            AnyTo(sm, roll, 0.1f, BoolIf("Rolling", true));
            AnyTo(sm, jump, 0.12f, BoolIf("Grounded", false));
            AnyTo(sm, atk, 0.1f, BoolIf("Attacking", true));

            StateTo(idle, walk, 0.1f, 0.1f, FloatGreater("Speed", 0.04f));
            StateTo(walk, run, 0.25f, 0.15f, FloatGreater("Speed", 0.5f));
            StateTo(run, walk, 0.25f, 0.15f, FloatLess("Speed", 0.5f));
            StateTo(walk, idle, 0.2f, 0.1f, FloatLess("Speed", 0.04f));
            StateTo(run, idle, 0.3f, 0.1f, FloatLess("Speed", 0.04f));
            StateTo(roll, idle, 0.4f, 0.1f, BoolIf("Rolling", false));
            StateTo(jump, idle, 0.2f, 0.12f, BoolIf("Grounded", true));
            StateTo(atk, idle, 0.28f, 0.12f, BoolIf("Attacking", false));
            StateTo(atk, run, 0.28f, 0.12f, BoolIf("Attacking", false), FloatGreater("Speed", 0.5f));

            AssetDatabase.SaveAssets();
            HasParameters = true;
            return ctrl;
        }

        // ---------------------------------------------------------------- controller helpers

        private struct StateCond
        {
            public string param;
            public float threshold;
            public bool greater;   // true: Greater / If, false: Less / Not
        }

        private static StateCond BoolIf(string param, bool ifTrue)
        {
            return new StateCond { param = param, threshold = 0f, greater = ifTrue };
        }

        private static StateCond FloatGreater(string param, float v)
        {
            return new StateCond { param = param, threshold = v, greater = true };
        }

        private static StateCond FloatLess(string param, float v)
        {
            return new StateCond { param = param, threshold = v, greater = false };
        }

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, string clipPart)
        {
            AnimatorState st = sm.AddState(name);
            if (TryGetClip(clipPart, out AnimationClip clip)) st.motion = clip;
            return st;
        }

        private static void AnyTo(AnimatorStateMachine sm, AnimatorState to, float duration, params StateCond[] conds)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false;
            tr.duration = duration;
            foreach (StateCond c in conds)
            {
                AnimatorConditionMode mode = c.greater
                    ? (c.threshold == 0f ? AnimatorConditionMode.If : AnimatorConditionMode.Greater)
                    : (c.threshold == 0f ? AnimatorConditionMode.IfNot : AnimatorConditionMode.Less);
                tr.AddCondition(mode, c.threshold, c.param);
            }
        }

        private static void StateTo(AnimatorState from, AnimatorState to, float exitTime, float duration, params StateCond[] conds)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = exitTime > 0f;
            tr.exitTime = exitTime;
            tr.duration = duration;
            foreach (StateCond c in conds)
            {
                AnimatorConditionMode mode = c.greater
                    ? (c.threshold == 0f ? AnimatorConditionMode.If : AnimatorConditionMode.Greater)
                    : (c.threshold == 0f ? AnimatorConditionMode.IfNot : AnimatorConditionMode.Less);
                tr.AddCondition(mode, c.threshold, c.param);
            }
        }
    }
}