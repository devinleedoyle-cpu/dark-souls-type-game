using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    public static partial class PrototypeSceneBuilder
    {
        /// <summary>
        /// Swaps the primitive heroine for the licensed Quaternius knight (CC0):
        /// instantiates the FBX, attaches the shared AnimatorController + runtime
        /// driver, hangs the licensed sword off the right hand and rebuilds the
        /// invisible SwordPivot/Hitbox contract PlayerCombat already swings.
        /// Returns false (-> primitive Banshee fallback) if the pack is missing.
        /// </summary>
        private static bool BuildKnightPlayerRider(Transform riderRoot)
        {
            if (!KnightCharacterRig.PrepareKnightImport()) return false;
            GameObject knight = KnightCharacterRig.LoadKnight();
            if (knight == null) return false;

            GameObject rig = Object.Instantiate(knight);
            rig.name = "KnightCharacter";
            rig.transform.SetParent(riderRoot, false);
            rig.transform.localPosition = new Vector3(0f, 0f, 0f);
            rig.transform.localScale = Vector3.one;
            rig.layer = PlayerLayerIdx;

            Animator animator = rig.GetComponent<Animator>();
            if (animator == null) animator = rig.AddComponent<Animator>();
            animator.runtimeAnimatorController = KnightCharacterRig.GetOrCreateAnimator();
            animator.applyRootMotion = false;

            ModelAnimatorDriver driver = rig.AddComponent<ModelAnimatorDriver>();
            driver.animator = animator;
            driver.controller = playerController;
            driver.combat = playerCombat;
            driver.health = playerHealth;
            driver.hasParams = KnightCharacterRig.HasParameters;

            AttachKnightSword(riderRoot, rig.transform);

            return true;
        }

        /// <summary>Licensed sword in the right hand (visual) + invisible combat pivot/hitbox.</summary>
        private static void AttachKnightSword(Transform riderRoot, Transform rig)
        {
            Transform hand = FindRightHand(rig);
            GameObject swordModel = KnightCharacterRig.LoadSword();
            if (swordModel != null)
            {
                GameObject sword = Object.Instantiate(swordModel);
                sword.name = "KnightSword";
                sword.transform.SetParent(hand != null ? hand : rig, false);
                sword.transform.localScale = Vector3.one * 0.01f; // Quaternius FBX holds cm-scale meshes
                if (hand != null)
                {
                    sword.transform.localPosition = new Vector3(0f, 0.04f, 0.08f);
                    sword.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
                else
                {
                    sword.transform.localPosition = new Vector3(0.35f, 1.0f, 0f);
                }
                foreach (Transform c in sword.GetComponentsInChildren<Transform>(true))
                    c.gameObject.layer = PlayerLayerIdx;
            }

            GameObject pivot = new GameObject("SwordPivot");
            pivot.transform.SetParent(riderRoot, false);
            pivot.transform.localPosition = new Vector3(0.55f, 1.05f, 0.35f);
            pivot.layer = PlayerLayerIdx;

            GameObject hitboxGO = new GameObject("SwordHitbox");
            hitboxGO.transform.SetParent(pivot.transform, false);
            hitboxGO.transform.localPosition = new Vector3(1.6f, 0f, 0f);
            hitboxGO.layer = PlayerLayerIdx;
            Hitbox hitbox = hitboxGO.AddComponent<Hitbox>();

            playerCombat.swordPivot = pivot.transform;
            playerCombat.hitbox = hitbox;
        }

        /// <summary>Best-effort scan for the right-hand bone across common rig namings.</summary>
        private static Transform FindRightHand(Transform root)
        {
            string[] tokens =
            {
                "middlehand.r", "palm.r", "hand.r", "hand_r", "hand_right", "righthand",
                "right_hand", "handright", "handr", "hand.rh", "wrist.r", "wrist_r", "wrist_right"
            };

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name.ToLowerInvariant();
                foreach (string tok in tokens)
                {
                    if (name == tok || name.Contains("_" + tok) || name.Contains(tok + "_") || name.Contains("." + tok))
                        return t;
                }
            }
            return null;
        }
    }
}