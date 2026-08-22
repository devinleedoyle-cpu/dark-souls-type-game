using UnityEditor;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Composite-primitive "assets": reusable prop kits (trees, graves, statues,
    /// wrecks, chests), the female protagonist's on-foot model, upgraded enemy
    /// looks, and two new enemy types (fast Sea Hound + ranged Tide Caller).
    /// Everything is built from primitives + materials so the whole project stays
    /// dependency-free and the binary-safe for the user.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // ---------------------------------------------------------------- part helper

        /// <summary>Adds a primitive part as a child (local position/scale, inherits rotation).</summary>
        private static GameObject Part(GameObject parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 scale, Material mat, bool solid = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = localPos;
            AddMesh(go, type, mat, scale);

            if (solid)
            {
                // The transform scale is already applied to the mesh; keep the collider
                // at unit size so it matches the mesh exactly (no double-scaling).
                if (type == PrimitiveType.Cube)
                {
                    BoxCollider bc = go.AddComponent<BoxCollider>();
                    bc.size = Vector3.one;
                }
                else if (type == PrimitiveType.Sphere)
                {
                    SphereCollider sc = go.AddComponent<SphereCollider>();
                    sc.radius = 0.5f;
                }
                else if (type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule)
                {
                    CapsuleCollider cap = go.AddComponent<CapsuleCollider>();
                    cap.height = 1f;
                    cap.radius = 0.5f;
                }
            }
            return go;
        }

        // ---------------------------------------------------------------- the female hero ("Bonus Banshee")

        /// <summary>
        /// Builds the on-foot female protagonist under the Rider root: slim body,
        /// silver ponytail, skirt, boots, gloves and an equipped longsword that
        /// PlayerCombat swings, plus the Hitbox it hits with.
        /// </summary>
        private static void BuildFemaleRider(Transform rider)
        {
            Material skin  = EnsureMaterial("Hero_Skin", new Color(0.93f, 0.82f, 0.73f));
            Material hair  = EnsureMaterial("Hero_Hair", new Color(0.9f, 0.9f, 0.96f), new Color(0.35f, 0.35f, 0.4f));
            Material cloth = EnsureMaterial("Hero_Cloth", new Color(0.17f, 0.21f, 0.3f), new Color(0.03f, 0.04f, 0.07f));
            Material trim  = EnsureMaterial("Hero_Trim", new Color(0.82f, 0.7f, 0.42f), new Color(0.3f, 0.24f, 0.12f));
            Material boots = EnsureMaterial("Hero_Boot", new Color(0.13f, 0.13f, 0.16f));
            Material sword = EnsureMaterial("Sword_Material", new Color(0.75f, 0.78f, 0.82f), new Color(0.55f, 0.58f, 0.62f));

            // Head + silver hair (bangs, crown and a long ponytail).
            Part(rider.gameObject, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0.02f), new Vector3(0.24f, 0.28f, 0.24f), skin);
            Part(rider.gameObject, "HairCrown", PrimitiveType.Sphere, new Vector3(0f, 1.8f, 0.06f), new Vector3(0.28f, 0.24f, 0.28f), hair);
            Part(rider.gameObject, "HairPony", PrimitiveType.Capsule, new Vector3(0f, 1.5f, -0.12f), new Vector3(0.15f, 0.6f, 0.15f), hair);
            Part(rider.gameObject, "Bangs", PrimitiveType.Cube, new Vector3(0f, 1.7f, 0.1f), new Vector3(0.24f, 0.05f, 0.06f), hair);

            // Torso: bodice, trim band, flared skirt.
            Part(rider.gameObject, "Torso", PrimitiveType.Capsule, new Vector3(0f, 1.1f, 0f), new Vector3(0.46f, 0.85f, 0.46f), cloth);
            Part(rider.gameObject, "TrimBand", PrimitiveType.Cube, new Vector3(0f, 0.98f, 0.13f), new Vector3(0.42f, 0.12f, 0.1f), trim);
            Part(rider.gameObject, "Skirt", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.74f, 0.5f, 0.74f), cloth);
            Part(rider.gameObject, "BodicePlate", PrimitiveType.Cube, new Vector3(0f, 1.32f, 0.14f), new Vector3(0.3f, 0.44f, 0.08f), trim);

            // Legs + boots.
            Part(rider.gameObject, "LegL", PrimitiveType.Capsule, new Vector3(-0.13f, 0.42f, 0f), new Vector3(0.15f, 0.6f, 0.15f), skin);
            Part(rider.gameObject, "LegR", PrimitiveType.Capsule, new Vector3(0.13f, 0.42f, 0f), new Vector3(0.15f, 0.6f, 0.15f), skin);
            Part(rider.gameObject, "BootL", PrimitiveType.Cube, new Vector3(-0.13f, 0.09f, 0.02f), new Vector3(0.18f, 0.22f, 0.3f), boots);
            Part(rider.gameObject, "BootR", PrimitiveType.Cube, new Vector3(0.13f, 0.09f, 0.02f), new Vector3(0.18f, 0.22f, 0.3f), boots);

            // Arms, gloves, pauldrons.
            Part(rider.gameObject, "ArmL", PrimitiveType.Capsule, new Vector3(-0.34f, 1.24f, 0f), new Vector3(0.12f, 0.6f, 0.12f), skin);
            Part(rider.gameObject, "ArmR", PrimitiveType.Capsule, new Vector3(0.34f, 1.24f, 0f), new Vector3(0.12f, 0.6f, 0.12f), skin);
            Part(rider.gameObject, "GloveL", PrimitiveType.Sphere, new Vector3(-0.42f, 0.92f, 0f), new Vector3(0.16f, 0.16f, 0.16f), boots);
            Part(rider.gameObject, "GloveR", PrimitiveType.Sphere, new Vector3(0.42f, 0.92f, 0f), new Vector3(0.16f, 0.16f, 0.16f), boots);
            Part(rider.gameObject, "ShoulderL", PrimitiveType.Sphere, new Vector3(-0.42f, 1.52f, 0f), new Vector3(0.22f, 0.22f, 0.22f), trim);
            Part(rider.gameObject, "ShoulderR", PrimitiveType.Sphere, new Vector3(0.42f, 1.52f, 0f), new Vector3(0.22f, 0.22f, 0.22f), trim);
            Part(rider.gameObject, "Pendant", PrimitiveType.Sphere, new Vector3(0f, 0.98f, 0.22f), new Vector3(0.11f, 0.11f, 0.11f), trim);

            // Sword assembly on the pivot PlayerCombat swings.
            GameObject swordPivot = new GameObject("SwordPivot");
            swordPivot.transform.SetParent(rider, false);
            swordPivot.transform.localPosition = new Vector3(0.55f, 1.05f, 0.35f);
            swordPivot.layer = PlayerLayerIdx;

            Part(swordPivot, "Handle", PrimitiveType.Cube, new Vector3(0.98f, 0f, 0f), new Vector3(0.22f, 0.08f, 0.08f), boots);
            Part(swordPivot, "Guard", PrimitiveType.Cube, new Vector3(1.12f, 0f, 0f), new Vector3(0.3f, 0.06f, 0.16f), trim);
            Part(swordPivot, "Blade", PrimitiveType.Cube, new Vector3(1.55f, 0f, 0f), new Vector3(2.2f, 0.07f, 0.12f), sword);

            GameObject hitboxGO = new GameObject("SwordHitbox");
            hitboxGO.transform.SetParent(swordPivot.transform, false);
            hitboxGO.transform.localPosition = new Vector3(1.6f, 0f, 0f);
            hitboxGO.layer = PlayerLayerIdx;
            Hitbox hitbox = hitboxGO.AddComponent<Hitbox>();

            playerCombat.swordPivot = swordPivot.transform;
            playerCombat.hitbox = hitbox;
        }

        // ---------------------------------------------------------------- upgraded enemy looks

        /// <summary>Blood Knight visual extras: helmet, eye-glint, pauldrons, cloak, greaves, big axe head.</summary>
        private static void BuildKnightLook(GameObject root)
        {
            Material metal = EnsureMaterial("Knight_Metal", new Color(0.16f, 0.16f, 0.2f), new Color(0.03f, 0.03f, 0.05f));
            Material red   = EnsureMaterial("Enemy_Material", new Color(0.38f, 0.08f, 0.1f), new Color(0.25f, 0.02f, 0.03f));
            Material eye   = EnsureMaterial("Knight_Eye", new Color(1f, 0.25f, 0.1f), new Color(1f, 0.2f, 0.06f));
            Material axe   = EnsureMaterial("Axe_Material", new Color(0.6f, 0.65f, 0.7f), new Color(0.3f, 0.3f, 0.35f));

            Part(root, "Helmet", PrimitiveType.Cube, new Vector3(0f, 1.96f, 0f), new Vector3(0.5f, 0.5f, 0.5f), metal);
            Part(root, "EyeGlint", PrimitiveType.Cube, new Vector3(0f, 1.96f, 0.27f), new Vector3(0.32f, 0.06f, 0.04f), eye);
            Part(root, "PaulL", PrimitiveType.Sphere, new Vector3(-0.5f, 1.78f, 0f), new Vector3(0.3f, 0.3f, 0.3f), metal);
            Part(root, "PaulR", PrimitiveType.Sphere, new Vector3(0.5f, 1.78f, 0f), new Vector3(0.3f, 0.3f, 0.3f), metal);
            Part(root, "Cloak", PrimitiveType.Sphere, new Vector3(0f, 1.28f, -0.3f), new Vector3(0.75f, 0.85f, 0.5f), red);
            Part(root, "LegArmL", PrimitiveType.Capsule, new Vector3(-0.28f, 0.55f, 0f), new Vector3(0.22f, 0.6f, 0.22f), metal);
            Part(root, "LegArmR", PrimitiveType.Capsule, new Vector3(0.28f, 0.55f, 0f), new Vector3(0.22f, 0.6f, 0.22f), metal);
            Part(root, "GreaveL", PrimitiveType.Cube, new Vector3(-0.28f, 0.12f, 0.02f), new Vector3(0.28f, 0.24f, 0.36f), metal);
            Part(root, "GreaveR", PrimitiveType.Cube, new Vector3(0.28f, 0.12f, 0.02f), new Vector3(0.28f, 0.24f, 0.36f), metal);

            // Beefier head on the axe (find the WeaponPivot child built by BuildEnemy).
            Transform pivot = root.transform.Find("WeaponPivot");
            if (pivot != null)
            {
                Part(pivot.gameObject, "AxeHead", PrimitiveType.Cube, new Vector3(2.1f, 0.22f, 0f), new Vector3(0.6f, 0.5f, 0.14f), axe);
                Part(pivot.gameObject, "AxeEdge", PrimitiveType.Cube, new Vector3(2.1f, 0.22f, 0f), new Vector3(0.64f, 0.3f, 0.18f), eye);
            }
        }

        /// <summary>Hollow Archer visual extras: hood, hollow face, cloak, quiver.</summary>
        private static void BuildArcherLook(GameObject root)
        {
            Material hood = EnsureMaterial("Archer_Material", new Color(0.2f, 0.3f, 0.24f), new Color(0.03f, 0.1f, 0.06f));
            Material skin = EnsureMaterial("Hollow_Skin", new Color(0.58f, 0.58f, 0.58f), new Color(0.15f, 0.15f, 0.15f));

            Part(root, "Hood", PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0.02f), new Vector3(0.32f, 0.34f, 0.32f), hood);
            Part(root, "Face", PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0.14f), new Vector3(0.18f, 0.19f, 0.18f), skin);
            Part(root, "Cloak", PrimitiveType.Sphere, new Vector3(0f, 1.05f, -0.2f), new Vector3(0.5f, 0.6f, 0.42f), hood);
            Part(root, "LegL", PrimitiveType.Capsule, new Vector3(-0.17f, 0.42f, 0f), new Vector3(0.15f, 0.5f, 0.15f), skin);
            Part(root, "LegR", PrimitiveType.Capsule, new Vector3(0.17f, 0.42f, 0f), new Vector3(0.15f, 0.5f, 0.15f), skin);
            Part(root, "BootL", PrimitiveType.Cube, new Vector3(-0.17f, 0.1f, 0.04f), new Vector3(0.2f, 0.24f, 0.34f), hood);
            Part(root, "BootR", PrimitiveType.Cube, new Vector3(0.17f, 0.1f, 0.04f), new Vector3(0.2f, 0.24f, 0.34f), hood);
            Part(root, "Quiver", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.4f), new Vector3(0.14f, 0.44f, 0.1f), skin);
        }

        /// <summary>Sea Hound: a fast, low quadruped. Built from primitives only.</summary>
        private static void BuildSeaHound(Vector3 pos)
        {
            GameObject hound = new GameObject("SeaHound");
            hound.layer = EnemyLayerIdx;

            CharacterController cc = hound.AddComponent<CharacterController>();
            cc.height = 0.9f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.45f, 0f);

            Health health = hound.AddComponent<Health>();
            SetPrivateField(health, "maxHealth", 130f);

            EnemyController ec = hound.AddComponent<EnemyController>();
            ec.displayName = "Sea Hound";
            ec.soulValue = 20;
            ec.moveSpeed = 7.5f;
            ec.turnSpeed = 11f;
            ec.damage = 11f;
            ec.aggroRange = 12f;
            ec.deaggroRange = 22f;
            ec.attackRange = 1.6f;
            ec.windupTime = 0.35f;
            ec.activeTime = 0.18f;
            ec.recoveryTime = 0.45f;
            ec.attackCooldown = 1.1f;
            ec.lungeSpeed = 5.5f;
            ec.hitRange = 1.8f;
            ec.hitAngle = 90f;
            ec.staggerDuration = 0.35f;
            ec.knockbackForce = 5f;
            ec.baseGlow = new Color(0f, 0.25f, 0.3f);
            ec.telegraphGlow = new Color(0f, 0.8f, 0.8f);

            Material bodyM  = EnsureMaterial("Hound_Body", new Color(0.16f, 0.22f, 0.28f), new Color(0.02f, 0.06f, 0.09f));
            Material eyeM   = EnsureMaterial("Hound_Eye", new Color(0f, 0.9f, 1f), new Color(0f, 0.9f, 1f));

            Part(hound, "HoundBody", PrimitiveType.Capsule, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.75f, 0.55f), bodyM);
            Part(hound, "Head", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0.5f), new Vector3(0.32f, 0.28f, 0.36f), bodyM);
            Part(hound, "Snout", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.78f), new Vector3(0.17f, 0.13f, 0.22f), bodyM);
            Part(hound, "EarL", PrimitiveType.Cube, new Vector3(-0.14f, 0.72f, 0.46f), new Vector3(0.09f, 0.18f, 0.05f), bodyM);
            Part(hound, "EarR", PrimitiveType.Cube, new Vector3(0.14f, 0.72f, 0.46f), new Vector3(0.09f, 0.18f, 0.05f), bodyM);
            Part(hound, "EyeL", PrimitiveType.Cube, new Vector3(-0.09f, 0.59f, 0.66f), new Vector3(0.05f, 0.04f, 0.02f), eyeM);
            Part(hound, "EyeR", PrimitiveType.Cube, new Vector3(0.09f, 0.59f, 0.66f), new Vector3(0.05f, 0.04f, 0.02f), eyeM);
            Part(hound, "Tail", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, -0.6f), new Vector3(0.07f, 0.55f, 0.07f), bodyM);

            Vector3[] legOff = { new Vector3(-0.17f, 0.21f, 0.3f), new Vector3(0.17f, 0.21f, 0.3f),
                                 new Vector3(-0.17f, 0.21f, -0.3f), new Vector3(0.17f, 0.21f, -0.3f) };
            foreach (Vector3 off in legOff)
                Part(hound, "Leg", PrimitiveType.Capsule, off, new Vector3(0.13f, 0.42f, 0.13f), bodyM);

            hound.transform.position = pos;
        }

        /// <summary>Tide Caller: a robed coast cultist who keeps its distance and hurls orbs. Ranged mode.</summary>
        private static void BuildTideCaller(Vector3 pos)
        {
            GameObject caller = new GameObject("TideCaller");
            caller.layer = EnemyLayerIdx;

            CharacterController cc = caller.AddComponent<CharacterController>();
            cc.height = 2.1f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 1.05f, 0f);

            Health health = caller.AddComponent<Health>();
            SetPrivateField(health, "maxHealth", 170f);

            EnemyController ec = caller.AddComponent<EnemyController>();
            ec.displayName = "Tide Caller";
            ec.isRanged = true;
            ec.soulValue = 45;
            ec.moveSpeed = 2.6f;
            ec.turnSpeed = 5.5f;
            ec.aggroRange = 16f;
            ec.deaggroRange = 28f;
            ec.windupTime = 1f;
            ec.activeTime = 0.15f;
            ec.recoveryTime = 0.8f;
            ec.attackCooldown = 2.8f;
            ec.projectileDamage = 16f;
            ec.preferredRange = 11f;
            ec.minEngageRange = 6f;
            ec.baseGlow = new Color(0f, 0.3f, 0.4f);
            ec.telegraphGlow = new Color(0.3f, 0.9f, 1f);

            Material robe = EnsureMaterial("Caller_Robe", new Color(0.14f, 0.28f, 0.38f), new Color(0.02f, 0.08f, 0.12f));
            Material orb  = EnsureMaterial("Caller_Orb", new Color(0.3f, 0.8f, 1f), new Color(0.3f, 0.85f, 1f));
            Material skin = EnsureMaterial("Hollow_Skin", new Color(0.4f, 0.5f, 0.55f), new Color(0.1f, 0.2f, 0.25f));

            Part(caller, "Robe", PrimitiveType.Capsule, new Vector3(0f, 1.1f, 0f), new Vector3(0.58f, 1.05f, 0.58f), robe);
            Part(caller, "Hood", PrimitiveType.Sphere, new Vector3(0f, 1.7f, 0.02f), new Vector3(0.34f, 0.34f, 0.34f), robe);
            Part(caller, "Face", PrimitiveType.Sphere, new Vector3(0f, 1.7f, 0.16f), new Vector3(0.18f, 0.19f, 0.18f), skin);
            GameObject staffPivot = new GameObject("StaffPivot");
            staffPivot.transform.SetParent(caller.transform, false);
            staffPivot.transform.localPosition = new Vector3(0.4f, 1.2f, 0.3f);
            Part(staffPivot, "Staff", PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.06f, 1.6f, 0.06f), robe);
            Part(staffPivot, "Orb", PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0f), new Vector3(0.28f, 0.28f, 0.28f), orb);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(caller.transform, false);
            muzzle.transform.localPosition = new Vector3(0.3f, 1.5f, 0.7f);
            ec.projectileSpawn = muzzle.transform;

            GameObject proj = new GameObject("CallerProjectile");
            proj.transform.SetParent(caller.transform, false);
            proj.layer = EnemyLayerIdx;
            proj.SetActive(false);
            Projectile.CreateVisual(proj);
            Projectile shot = proj.AddComponent<Projectile>();
            shot.hitMask = Layers.PlayerMask;
            ec.projectilePrefab = shot;

            caller.transform.position = pos;
        }

        // ---------------------------------------------------------------- prop kits

        private static void BuildTree(Vector3 pos, float s, Material leafMat = null)
        {
            Material trunk = EnsureMaterial("Tree_Bark", new Color(0.3f, 0.22f, 0.16f));
            Material leaf  = leafMat ?? EnsureMaterial("Tree_Leaf", new Color(0.22f, 0.34f, 0.2f));

            Box("Tree_Trunk", new Vector3(0.28f * s, 1.8f * s, 0.28f * s), pos + Vector3.up * (0.9f * s), trunk);
            Sphere("Tree_CanopyA", 0.7f * s, pos + Vector3.up * (2.1f * s), leaf);
            Sphere("Tree_CanopyB", 0.5f * s, pos + new Vector3(0.5f * s, 1.75f * s, 0f), leaf);
            Sphere("Tree_CanopyC", 0.5f * s, pos + new Vector3(-0.5f * s, 1.75f * s, 0f), leaf);
        }

        private static void BuildDeadTree(Vector3 pos)
        {
            Material ash = EnsureMaterial("Charred_Wood", new Color(0.1f, 0.09f, 0.08f));

            GameObject tree = new GameObject("DeadTree");
            tree.transform.position = pos;
            Part(tree, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.16f), ash);
            Part(tree, "BranchL", PrimitiveType.Cylinder, new Vector3(-0.5f, 1.6f, 0f), new Vector3(0.08f, 0.9f, 0.08f), ash);
            Part(tree, "BranchR", PrimitiveType.Cylinder, new Vector3(0.55f, 1.3f, 0.1f), new Vector3(0.08f, 0.7f, 0.08f), ash);
            Part(tree, "BranchTop", PrimitiveType.Cylinder, new Vector3(0f, 2.1f, -0.05f), new Vector3(0.07f, 0.6f, 0.07f), ash);
        }

        private static void BuildGrave(Vector3 pos, float rotZ = 6f)
        {
            Material stone = EnsureMaterial("Grave_Stone", new Color(0.32f, 0.3f, 0.34f), new Color(0.06f, 0.05f, 0.07f));

            GameObject grave = new GameObject("Grave");
            grave.transform.position = pos;
            Part(grave, "Base", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.95f, 0.2f, 0.42f), stone, true);
            GameObject slab = Part(grave, "Slab", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 1.0f, 0.14f), stone);
            slab.transform.localRotation = Quaternion.Euler(rotZ * 0.4f, 0f, rotZ);
        }

        private static void BuildRuinedColumn(Vector3 pos, float height = 3f)
        {
            Material ruin = EnsureMaterial("Ruin_Stone", new Color(0.18f, 0.18f, 0.22f), new Color(0.03f, 0.03f, 0.05f));

            GameObject column = new GameObject("RuinedColumn");
            column.transform.position = pos;
            Part(column, "Column", PrimitiveType.Cylinder, new Vector3(0f, height * 0.5f, 0f), new Vector3(1f, height, 1f), ruin, true);
            Part(column, "Cap", PrimitiveType.Cylinder, new Vector3(0.6f, height - 0.35f, 0.4f), new Vector3(0.9f, 0.35f, 0.9f), ruin);
            Part(column, "RubbleA", PrimitiveType.Sphere, new Vector3(-0.8f, 0.2f, 0.3f), new Vector3(0.5f, 0.5f, 0.5f), ruin);
            Part(column, "RubbleB", PrimitiveType.Sphere, new Vector3(0.7f, 0.14f, -0.5f), new Vector3(0.35f, 0.35f, 0.35f), ruin);
        }

        private static void BuildStatue(Vector3 pos, float rotY, float s = 1f)
        {
            Material stone = EnsureMaterial("Statue_Stone", new Color(0.38f, 0.4f, 0.45f), new Color(0.08f, 0.08f, 0.1f));

            GameObject statue = new GameObject("Statue");
            statue.transform.position = pos;
            statue.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(statue, "Plinth", PrimitiveType.Cube, new Vector3(0f, 0.25f * s, 0f), new Vector3(1.3f * s, 0.5f * s, 1.3f * s), stone, true);
            Part(statue, "Body", PrimitiveType.Capsule, new Vector3(0f, 1.1f * s, 0f), new Vector3(0.55f * s, 1.0f * s, 0.55f * s), stone);
            Part(statue, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.75f * s, 0f), new Vector3(0.44f * s, 0.44f * s, 0.44f * s), stone);
            Part(statue, "Helm", PrimitiveType.Cube, new Vector3(0f, 2.0f * s, 0f), new Vector3(0.55f * s, 0.3f * s, 0.55f * s), stone);
            Part(statue, "ArmL", PrimitiveType.Capsule, new Vector3(-0.65f * s, 1.35f * s, 0f), new Vector3(0.25f * s, 0.75f * s, 0.25f * s), stone);
            Part(statue, "ArmR", PrimitiveType.Capsule, new Vector3(0.65f * s, 1.35f * s, 0f), new Vector3(0.25f * s, 0.75f * s, 0.25f * s), stone);
            Part(statue, "Spear", PrimitiveType.Cylinder, new Vector3(0.5f * s, 1.35f * s, 0f), new Vector3(0.07f * s, 2.6f * s, 0.07f * s), stone);
        }

        private static void BuildThrone(Vector3 pos, float rotY)
        {
            Material stone = EnsureMaterial("Throne_Stone", new Color(0.15f, 0.17f, 0.22f), new Color(0.02f, 0.03f, 0.05f));

            GameObject throne = new GameObject("Throne");
            throne.transform.position = pos;
            throne.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(throne, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(1.7f, 0.4f, 1.5f), stone);
            Part(throne, "Back", PrimitiveType.Cube, new Vector3(0f, 1.6f, -0.75f), new Vector3(0.5f, 2.6f, 2.0f), stone);
            Part(throne, "ArmL", PrimitiveType.Cube, new Vector3(-0.95f, 0.7f, 0f), new Vector3(0.35f, 0.9f, 1.4f), stone);
            Part(throne, "ArmR", PrimitiveType.Cube, new Vector3(0.95f, 0.7f, 0f), new Vector3(0.35f, 0.9f, 1.4f), stone);
            Part(throne, "TideRest", PrimitiveType.Sphere, new Vector3(0f, 0.6f, 0.6f), new Vector3(0.9f, 0.45f, 0.35f), stone);
        }

        private static void BuildWreckedBoat(Vector3 pos, float rotY = 0f)
        {
            Material wood = EnsureMaterial("Boat_Wood", new Color(0.32f, 0.21f, 0.13f));

            GameObject boat = new GameObject("WreckedBoat");
            boat.transform.position = pos;
            boat.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(boat, "Hull", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(5.5f, 0.7f, 1.5f), wood);
            Part(boat, "Keel", PrimitiveType.Cube, new Vector3(0f, 0.1f, -0.3f), new Vector3(0.4f, 0.3f, 2.6f), wood);
            Part(boat, "Mast", PrimitiveType.Cylinder, new Vector3(0.9f, 1.5f, 0f), new Vector3(0.16f, 3.4f, 0.16f), wood);
            Part(boat, "Plank", PrimitiveType.Cube, new Vector3(1.6f, 0.5f, 0.7f), new Vector3(1.9f, 0.16f, 0.7f), wood);
            Part(boat, "RibA", PrimitiveType.Cube, new Vector3(-1.2f, 0.45f, 0f), new Vector3(0.14f, 0.55f, 1.7f), wood);
            Part(boat, "RowSeat", PrimitiveType.Cube, new Vector3(-2.1f, 0.45f, 0f), new Vector3(1.2f, 0.12f, 1.3f), wood);
        }

        private static void BuildChest(Vector3 pos, int souls, string label = "Open the chest")
        {
            Material woodMat = EnsureMaterial("Chest_Wood", new Color(0.42f, 0.3f, 0.18f));
            Material goldMat = EnsureMaterial("Chest_Gold", new Color(0.85f, 0.7f, 0.35f), new Color(0.3f, 0.24f, 0.1f));

            GameObject chest = new GameObject("LootChest");
            Part(chest, "ChestBase", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(1.0f, 0.6f, 0.7f), woodMat, true);
            Part(chest, "ChestLid", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(1.05f, 0.32f, 0.75f), woodMat);
            Part(chest, "Band", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0.28f), new Vector3(1.07f, 0.62f, 0.12f), goldMat);
            Part(chest, "Lock", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.34f), new Vector3(0.18f, 0.22f, 0.12f), goldMat);
            Part(chest, "Shine", PrimitiveType.Sphere, new Vector3(0f, 1.05f, 0f), new Vector3(0.18f, 0.18f, 0.18f), goldMat);

            chest.transform.position = pos;
            LootChest comp = chest.AddComponent<LootChest>();
            comp.souls = souls;
            comp.promptLabel = label;
        }

        private static void BuildRoadStrip(Vector3 center, Vector3 size)
        {
            Material road = EnsureMaterial("Road_Cobble", new Color(0.2f, 0.19f, 0.23f));
            Box("Road", size, center + Vector3.up * 0.015f, road);
        }

        // ---------------------------------------------------------------- town kit

        private static readonly Material[] TownWalls =
        {
            null, null, null, null
        };

        private static readonly Material[] TownRoofs =
        {
            null, null, null, null
        };

        private static Material TownWall(int i)
        {
            Color[] c =
            {
                new Color(0.82f, 0.76f, 0.6f),  // cream plaster
                new Color(0.66f, 0.55f, 0.45f), // timber brown
                new Color(0.62f, 0.68f, 0.74f), // pale blue
                new Color(0.72f, 0.6f, 0.55f)   // rosy plaster
            };
            if (TownWalls[i] == null)
                TownWalls[i] = EnsureMaterial("HouseWall_" + i, c[i], new Color(c[i].r * 0.08f, c[i].g * 0.08f, c[i].b * 0.08f));
            return TownWalls[i];
        }

        private static Material TownRoof(int i)
        {
            Color[] c =
            {
                new Color(0.62f, 0.24f, 0.2f),  // terracotta
                new Color(0.28f, 0.4f, 0.52f),  // slate blue
                new Color(0.32f, 0.46f, 0.3f),  // moss green
                new Color(0.45f, 0.42f, 0.38f)  // gray
            };
            if (TownRoofs[i] == null)
                TownRoofs[i] = EnsureMaterial("HouseRoof_" + i, c[i], new Color(c[i].r * 0.06f, c[i].g * 0.06f, c[i].b * 0.06f));
            return TownRoofs[i];
        }

        private static Material TimberMat()
        {
            return EnsureMaterial("Timber_Dark", new Color(0.3f, 0.22f, 0.15f), new Color(0.05f, 0.03f, 0.02f));
        }

        private static Material DoorMat()
        {
            return EnsureMaterial("Door_Plank", new Color(0.27f, 0.18f, 0.1f));
        }

        private static Material WindowMat()
        {
            return EnsureMaterial("Window_Warm", new Color(0.95f, 0.75f, 0.4f), new Color(0.6f, 0.4f, 0.15f));
        }

        private static Material LanternGlass()
        {
            return EnsureMaterial("Lantern_Glass", new Color(1f, 0.8f, 0.4f), new Color(1f, 0.6f, 0.2f));
        }

        /// <summary>A timber-and-plaster fantasy house with a colorful gabled roof.</summary>
        private static void BuildHouse(Vector3 pos, float rotY, int style)
        {
            Material wall = TownWall(style % 4);
            Material roof = TownRoof(style % 4);
            Material timber = TimberMat();
            Material door = DoorMat();
            Material win = WindowMat();

            GameObject house = new GameObject("House");
            house.transform.position = pos;
            house.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(house, "Foundation", PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(6.4f, 0.3f, 5.4f), wall, true);
            Part(house, "Walls", PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(6f, 2.7f, 5f), wall, true);
            Part(house, "Beam_Base", PrimitiveType.Cube, new Vector3(0f, 2.82f, 0f), new Vector3(6.1f, 0.18f, 5.1f), timber);
            Part(house, "Post_L", PrimitiveType.Cube, new Vector3(-2.7f, 1.5f, 0f), new Vector3(0.18f, 2.7f, 0.18f), timber);
            Part(house, "Post_R", PrimitiveType.Cube, new Vector3(2.7f, 1.5f, 0f), new Vector3(0.18f, 2.7f, 0.18f), timber);
            Part(house, "Post_FL", PrimitiveType.Cube, new Vector3(-2.7f, 1.5f, 2.2f), new Vector3(0.18f, 2.7f, 0.18f), timber);
            Part(house, "Post_FR", PrimitiveType.Cube, new Vector3(2.7f, 1.5f, 2.2f), new Vector3(0.18f, 2.7f, 0.18f), timber);

            // Gabled roof (ridge along local +z). The roof slabs must pitch so the
            // ridge-side edge rises to the peak and the eave-side edge drops to the wall.
            Part(house, "RoofL", PrimitiveType.Cube, new Vector3(-1.55f, 3.55f, 0f), new Vector3(3.5f, 0.22f, 5.9f), roof);
            house.transform.Find("RoofL").localRotation = Quaternion.Euler(0f, 0f, 28f);
            Part(house, "RoofR", PrimitiveType.Cube, new Vector3(1.55f, 3.55f, 0f), new Vector3(3.5f, 0.22f, 5.9f), roof);
            house.transform.Find("RoofR").localRotation = Quaternion.Euler(0f, 0f, -28f);
            Part(house, "Ridge", PrimitiveType.Cube, new Vector3(0f, 4.28f, 0f), new Vector3(0.5f, 0.2f, 5.95f), roof);

            Part(house, "Door", PrimitiveType.Cube, new Vector3(0f, 0.55f, 2.58f), new Vector3(0.95f, 1.05f, 0.08f), door);
            Part(house, "WinL", PrimitiveType.Cube, new Vector3(-1.9f, 1.55f, 2.59f), new Vector3(0.75f, 0.7f, 0.06f), win);
            Part(house, "WinR", PrimitiveType.Cube, new Vector3(1.9f, 1.55f, 2.59f), new Vector3(0.75f, 0.7f, 0.06f), win);
            Part(house, "Chimney", PrimitiveType.Cube, new Vector3(2.1f, 3.7f, -1.1f), new Vector3(0.5f, 1.5f, 0.5f), door);
        }

        /// <summary>A large timber barn for the farmsteads.</summary>
        private static void BuildBarn(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();
            Material roof = TownRoof(3);
            Material door = DoorMat();

            GameObject barn = new GameObject("Barn");
            barn.transform.position = pos;
            barn.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(barn, "Walls", PrimitiveType.Cube, new Vector3(0f, 1.6f, 0f), new Vector3(9f, 3.2f, 6f), wood, true);
            Part(barn, "RoofL", PrimitiveType.Cube, new Vector3(-2.35f, 3.8f, 0f), new Vector3(5.4f, 0.26f, 7f), roof);
            barn.transform.Find("RoofL").localRotation = Quaternion.Euler(0f, 0f, 27f);
            Part(barn, "RoofR", PrimitiveType.Cube, new Vector3(2.35f, 3.8f, 0f), new Vector3(5.4f, 0.26f, 7f), roof);
            barn.transform.Find("RoofR").localRotation = Quaternion.Euler(0f, 0f, -27f);
            Part(barn, "BigDoor", PrimitiveType.Cube, new Vector3(0f, 1.1f, 3.12f), new Vector3(2.4f, 2.2f, 0.1f), door);
            Part(barn, "Win", PrimitiveType.Cube, new Vector3(0f, 2f, -3.12f), new Vector3(0.8f, 0.8f, 0.06f), WindowMat());
        }

        private static void BuildMarketStall(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();
            Material awning = TownRoof(0);

            GameObject stall = new GameObject("MarketStall");
            stall.transform.position = pos;
            stall.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(stall, "Table", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(2.6f, 0.9f, 1.3f), wood, true);
            Part(stall, "Goods", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(1.8f, 0.3f, 0.9f), TownWall(1));
            Part(stall, "AwningL", PrimitiveType.Cube, new Vector3(-1.1f, 1.75f, 0f), new Vector3(1.7f, 0.08f, 1.8f), awning);
            stall.transform.Find("AwningL").localRotation = Quaternion.Euler(0f, 0f, 18f);
            Part(stall, "AwningR", PrimitiveType.Cube, new Vector3(1.1f, 1.75f, 0f), new Vector3(1.7f, 0.08f, 1.8f), awning);
            stall.transform.Find("AwningR").localRotation = Quaternion.Euler(0f, 0f, -18f);
            Part(stall, "PoleL", PrimitiveType.Cube, new Vector3(-1.2f, 1.5f, 0f), new Vector3(0.1f, 1.8f, 0.1f), wood);
            Part(stall, "PoleR", PrimitiveType.Cube, new Vector3(1.2f, 1.5f, 0f), new Vector3(0.1f, 1.8f, 0.1f), wood);
        }

        private static void BuildBarrel(Vector3 pos)
        {
            Material wood = EnsureMaterial("Barrel_Wood", new Color(0.42f, 0.3f, 0.16f));
            Material band = EnsureMaterial("Barrel_Band", new Color(0.2f, 0.2f, 0.24f));

            GameObject barrel = new GameObject("Barrel");
            barrel.transform.position = pos;
            Part(barrel, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.7f, 0.9f, 0.7f), wood, true);
            Part(barrel, "BandA", PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.73f, 0.12f, 0.73f), band);
            Part(barrel, "BandB", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.73f, 0.12f, 0.73f), band);
        }

        private static void BuildCrate(Vector3 pos, float s = 1f)
        {
            Material wood = EnsureMaterial("Crate_Wood", new Color(0.45f, 0.32f, 0.18f));
            Material band = EnsureMaterial("Barrel_Band", new Color(0.2f, 0.2f, 0.24f));

            GameObject crate = new GameObject("Crate");
            crate.transform.position = pos;
            Part(crate, "Box", PrimitiveType.Cube, new Vector3(0f, 0.5f * s, 0f), new Vector3(1.2f * s, 1.0f * s, 1.2f * s), wood, true);
            Part(crate, "CrossA", PrimitiveType.Cube, new Vector3(0f, 0.5f * s, 0f), new Vector3(1.25f * s, 0.12f * s, 0.15f * s), band);
            Part(crate, "CrossB", PrimitiveType.Cube, new Vector3(0f, 0.5f * s, 0f), new Vector3(0.15f * s, 0.12f * s, 1.25f * s), band);
        }

        private static void BuildFountain(Vector3 pos)
        {
            Material stone = EnsureMaterial("Fountain_Stone", new Color(0.42f, 0.44f, 0.48f));
            Material water = EnsureMaterial("Fountain_Water", new Color(0.2f, 0.6f, 0.8f, 0.7f));
            water.SetFloat("_Mode", 3f);
            water.SetOverrideTag("RenderType", "Transparent");
            water.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            water.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            water.SetInt("_ZWrite", 0);
            water.EnableKeyword("_ALPHABLEND_ON");
            water.renderQueue = 3000;

            GameObject fountain = new GameObject("Fountain");
            fountain.transform.position = pos;
            Part(fountain, "Basin", PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(3f, 0.6f, 3f), stone, true);
            Part(fountain, "Pool", PrimitiveType.Cylinder, new Vector3(0f, 0.56f, 0f), new Vector3(2.6f, 0.1f, 2.6f), water);
            Part(fountain, "Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), new Vector3(0.8f, 1.4f, 0.8f), stone, true);
            Part(fountain, "Bowl", PrimitiveType.Sphere, new Vector3(0f, 2.15f, 0f), new Vector3(1.3f, 0.6f, 1.3f), stone);
        }

        private static void BuildLampPost(Vector3 pos)
        {
            Material metal = EnsureMaterial("Lamp_Metal", new Color(0.12f, 0.12f, 0.14f));
            Material glass = LanternGlass();

            GameObject lamp = new GameObject("LampPost");
            lamp.transform.position = pos;
            Part(lamp, "Post", PrimitiveType.Cylinder, new Vector3(0f, 1.3f, 0f), new Vector3(0.14f, 2.6f, 0.14f), metal, true);
            Part(lamp, "Arm", PrimitiveType.Cube, new Vector3(0f, 2.55f, 0f), new Vector3(0.6f, 0.14f, 0.14f), metal);
            Part(lamp, "Lantern", PrimitiveType.Cube, new Vector3(0f, 2.85f, 0f), new Vector3(0.4f, 0.5f, 0.4f), glass);
            GameObject lightGO = new GameObject("Light");
            lightGO.transform.SetParent(lamp.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8f;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.7f, 0.3f);
        }

        private static void BuildFenceSegment(Vector3 pos, float rotY, float length)
        {
            Material wood = TimberMat();
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 3f) + 1);

            GameObject fence = new GameObject("Fence");
            fence.transform.position = pos;
            fence.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            for (int i = 0; i < posts; i++)
            {
                float x = -length * 0.5f + (length / (posts - 1)) * i;
                Part(fence, "Post" + i, PrimitiveType.Cube, new Vector3(x, 0.55f, 0f), new Vector3(0.14f, 1.1f, 0.14f), wood, true);
            }
            Part(fence, "RailA", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(length + 0.3f, 0.08f, 0.1f), wood);
            Part(fence, "RailB", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(length + 0.3f, 0.08f, 0.1f), wood);
        }

        private static void BuildChurchTower(Vector3 pos)
        {
            Material wall = TownWall(0);
            Material roof = TownRoof(3);
            Material win = WindowMat();

            GameObject tower = new GameObject("ChurchTower");
            tower.transform.position = pos;
            Part(tower, "Tower", PrimitiveType.Cube, new Vector3(0f, 6f, 0f), new Vector3(5.5f, 12f, 5.5f), wall, true);
            Part(tower, "Dome", PrimitiveType.Sphere, new Vector3(0f, 12.6f, 0f), new Vector3(5.5f, 2f, 5.5f), roof);
            Part(tower, "Spire", PrimitiveType.Cylinder, new Vector3(0f, 14.5f, 0f), new Vector3(0.5f, 3f, 0.5f), roof);
            Part(tower, "WinA", PrimitiveType.Cube, new Vector3(0f, 6.5f, 2.9f), new Vector3(1.2f, 2.2f, 0.06f), win);
            Part(tower, "WinB", PrimitiveType.Cube, new Vector3(0f, 9.5f, 2.9f), new Vector3(1f, 1.6f, 0.06f), win);
            Part(tower, "Door", PrimitiveType.Cube, new Vector3(0f, 0.5f, 2.9f), new Vector3(1.4f, 1.4f, 0.08f), DoorMat());
        }

        private static void BuildVillager(Vector3 pos, float rotY, int style)
        {
            Material cloth = TownWall(style % 4);
            Material skin = EnsureMaterial("Hero_Skin", new Color(0.93f, 0.82f, 0.73f));
            Material hair = EnsureMaterial("Hero_Hair", new Color(0.55f, 0.42f, 0.3f), new Color(0.1f, 0.07f, 0.05f));

            GameObject npc = new GameObject("Villager");
            npc.transform.position = pos;
            npc.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(npc, "Body", PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 1.1f, 0.55f), cloth);
            Part(npc, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.75f, 0f), new Vector3(0.42f, 0.42f, 0.42f), skin);
            Part(npc, "Hair", PrimitiveType.Sphere, new Vector3(0f, 1.82f, 0.05f), new Vector3(0.45f, 0.3f, 0.4f), hair);
            Part(npc, "Belt", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(0.58f, 0.12f, 0.58f), TimberMat());
            Part(npc, "LegL", PrimitiveType.Capsule, new Vector3(-0.14f, 0.4f, 0f), new Vector3(0.18f, 0.6f, 0.18f), cloth);
            Part(npc, "LegR", PrimitiveType.Capsule, new Vector3(0.14f, 0.4f, 0f), new Vector3(0.18f, 0.6f, 0.18f), cloth);
        }

        // ---------------------------------------------------------------- countryside / coast kit

        private static void BuildTent(Vector3 pos, float rotY)
        {
            Material cloth = EnsureMaterial("Tent_Cloth", new Color(0.55f, 0.5f, 0.4f), new Color(0.08f, 0.07f, 0.05f));

            GameObject tent = new GameObject("Tent");
            tent.transform.position = pos;
            tent.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(tent, "SideL", PrimitiveType.Cube, new Vector3(-0.6f, 0.7f, 0f), new Vector3(0.35f, 1.5f, 1.6f), cloth);
            tent.transform.Find("SideL").localRotation = Quaternion.Euler(0f, 0f, 55f);
            Part(tent, "SideR", PrimitiveType.Cube, new Vector3(0.6f, 0.7f, 0f), new Vector3(0.35f, 1.5f, 1.6f), cloth);
            tent.transform.Find("SideR").localRotation = Quaternion.Euler(0f, 0f, -55f);
            Part(tent, "Dark", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0f), new Vector3(1f, 0.9f, 0.9f), DoorMat());
        }

        private static void BuildHedge(Vector3 pos, float length)
        {
            Material bush = EnsureMaterial("Hedge_Leaf", new Color(0.22f, 0.36f, 0.18f));

            int n = Mathf.Max(3, Mathf.RoundToInt(length / 2f));
            for (int i = 0; i < n; i++)
            {
                float x = -length * 0.5f + (length / (n - 1)) * i;
                Sphere("HedgeBush", 0.85f, pos + new Vector3(x, 0.4f, 0f), bush);
            }
        }

        private static void BuildStoneBridge(Vector3 pos, float rotY, float span = 8f)
        {
            Material stone = EnsureMaterial("Bridge_Stone", new Color(0.4f, 0.38f, 0.36f));
            Material dark = EnsureMaterial("Stone_Wall", new Color(0.13f, 0.13f, 0.16f));

            GameObject bridge = new GameObject("StoneBridge");
            bridge.transform.position = pos;
            bridge.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(bridge, "Deck", PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(span + 1.5f, 0.55f, 6f), stone, true);
            Part(bridge, "AbutmentA", PrimitiveType.Cube, new Vector3(-span * 0.5f, 0.9f, 0f), new Vector3(2f, 2.6f, 7f), stone, true);
            Part(bridge, "AbutmentB", PrimitiveType.Cube, new Vector3(span * 0.5f, 0.9f, 0f), new Vector3(2f, 2.6f, 7f), stone, true);
            Part(bridge, "Arch", PrimitiveType.Cylinder, new Vector3(0f, 0.15f, 0f), new Vector3(span * 0.8f, 0.3f, 5f), dark);
            Part(bridge, "RailA", PrimitiveType.Cube, new Vector3(0f, 0.95f, -2.6f), new Vector3(span + 1.5f, 0.12f, 0.12f), stone);
            Part(bridge, "RailB", PrimitiveType.Cube, new Vector3(0f, 0.95f, 2.6f), new Vector3(span + 1.5f, 0.12f, 0.12f), stone);
        }

        private static void BuildStream(Vector3 pos, float rotY, float length)
        {
            Material water = EnsureMaterial("Stream_Water", new Color(0.18f, 0.5f, 0.7f, 0.7f));
            water.SetFloat("_Mode", 3f);
            water.SetOverrideTag("RenderType", "Transparent");
            water.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            water.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            water.SetInt("_ZWrite", 0);
            water.EnableKeyword("_ALPHABLEND_ON");
            water.renderQueue = 3000;

            GameObject stream = new GameObject("Stream");
            stream.transform.position = pos;
            stream.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Part(stream, "Water", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0f), new Vector3(2.8f, 0.12f, length), water);
        }

        private static void BuildPier(Vector3 pos, float rotY, float length)
        {
            Material wood = TimberMat();

            GameObject pier = new GameObject("Pier");
            pier.transform.position = pos;
            pier.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(pier, "Deck", PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(3f, 0.3f, length), wood, true);
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 3.5f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float z = -length * 0.5f + (length / (posts - 1)) * i;
                Part(pier, "PostA" + i, PrimitiveType.Cylinder, new Vector3(-1.2f, 0.15f, z), new Vector3(0.3f, 0.6f, 0.3f), wood);
                Part(pier, "PostB" + i, PrimitiveType.Cylinder, new Vector3(1.2f, 0.15f, z), new Vector3(0.3f, 0.6f, 0.3f), wood);
            }
            Part(pier, "RailA", PrimitiveType.Cube, new Vector3(-1.35f, 0.75f, 0f), new Vector3(0.1f, 0.12f, length), wood);
            Part(pier, "RailB", PrimitiveType.Cube, new Vector3(1.35f, 0.75f, 0f), new Vector3(0.1f, 0.12f, length), wood);
        }

        private static void BuildBoat(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();
            Material sail = EnsureMaterial("Sail_Cloth", new Color(0.85f, 0.84f, 0.78f));

            GameObject boat = new GameObject("Boat");
            boat.transform.position = pos;
            boat.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(boat, "Hull", PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(5f, 0.7f, 1.7f), wood, true);
            Part(boat, "Bow", PrimitiveType.Cube, new Vector3(0f, 0.5f, -1f), new Vector3(2.6f, 0.6f, 0.7f), wood);
            Part(boat, "Mast", PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 2.8f, 0.14f), wood);
            Part(boat, "Yard", PrimitiveType.Cube, new Vector3(0f, 2.7f, 0f), new Vector3(1.6f, 0.1f, 0.1f), wood);
            Part(boat, "Sail", PrimitiveType.Cube, new Vector3(0f, 1.7f, 0f), new Vector3(1.3f, 2f, 0.06f), sail);
            Part(boat, "RowSeat", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0.3f), new Vector3(2.2f, 0.1f, 0.4f), wood);
        }

        private static void BuildLighthouse(Vector3 pos)
        {
            Material lower = EnsureMaterial("Lighthouse_White", new Color(0.85f, 0.84f, 0.8f));
            Material upper = EnsureMaterial("Lighthouse_Red", new Color(0.6f, 0.22f, 0.2f));
            Material metal = EnsureMaterial("Lamp_Metal", new Color(0.12f, 0.12f, 0.14f));
            Material glass = LanternGlass();

            GameObject lighthouse = new GameObject("Lighthouse");
            lighthouse.transform.position = pos;

            Part(lighthouse, "Lower", PrimitiveType.Cylinder, new Vector3(0f, 5.5f, 0f), new Vector3(2.2f, 11f, 2.2f), lower, true);
            Part(lighthouse, "Upper", PrimitiveType.Cylinder, new Vector3(0f, 11.5f, 0f), new Vector3(1.7f, 4.5f, 1.7f), upper, true);
            Part(lighthouse, "LanternRoom", PrimitiveType.Cylinder, new Vector3(0f, 14f, 0f), new Vector3(1.4f, 1.6f, 1.4f), metal, true);
            Part(lighthouse, "LanternGlow", PrimitiveType.Sphere, new Vector3(0f, 14.4f, 0f), new Vector3(1.1f, 1.1f, 1.1f), glass);
            Part(lighthouse, "Crown", PrimitiveType.Sphere, new Vector3(0f, 15.3f, 0f), new Vector3(1f, 0.4f, 1f), metal);

            GameObject lightGO = new GameObject("Light");
            lightGO.transform.SetParent(lighthouse.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 14.4f, 0f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 40f;
            l.intensity = 3f;
            l.color = new Color(1f, 0.9f, 0.7f);
        }

        private static void BuildCliffRocks(Vector3 pos, float s)
        {
            Material rock = EnsureMaterial("Cliff_Rock", new Color(0.38f, 0.36f, 0.32f));

            GameObject cliff = new GameObject("CliffRocks");
            cliff.transform.position = pos;

            // All parts are solid so the cliff forms real, walkable-around terrain.
            Part(cliff, "RockA", PrimitiveType.Cube, new Vector3(0f, 2.5f * s, 0f), new Vector3(6f * s, 5f * s, 6f * s), rock, true);
            Part(cliff, "RockB", PrimitiveType.Sphere, new Vector3(-3f * s, 1.6f * s, 2f * s), new Vector3(4f * s, 4f * s, 4f * s), rock, true);
            Part(cliff, "RockC", PrimitiveType.Sphere, new Vector3(3f * s, 1.2f * s, -2f * s), new Vector3(3f * s, 3f * s, 3f * s), rock, true);
            Part(cliff, "RockD", PrimitiveType.Cube, new Vector3(2f * s, 0.8f * s, 3f * s), new Vector3(3f * s, 1.6f * s, 3f * s), rock, true);
        }

        // ---------------------------------------------------------------- contextual furniture kits
        // Every prop below exists because a specific place needs it: tables by the
        // tavern door, a forge in front of the smithy, fish racks at the harbour.

        private static void BuildTable(Vector3 pos, float rotY, float length = 2.2f)
        {
            Material wood = TimberMat();
            float w = 1.1f;

            GameObject table = new GameObject("Table");
            table.transform.position = pos;
            table.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(table, "Top", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(length, 0.08f, w), wood, true);
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -0.5f : 0.5f) * (length - 0.3f);
                Part(table, "LegA" + i, PrimitiveType.Cube, new Vector3(x, 0.4f, -0.45f), new Vector3(0.09f, 0.78f, 0.09f), wood, true);
                Part(table, "LegB" + i, PrimitiveType.Cube, new Vector3(x, 0.4f, 0.45f), new Vector3(0.09f, 0.78f, 0.09f), wood, true);
            }
        }

        private static void BuildChair(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();

            GameObject chair = new GameObject("Chair");
            chair.transform.position = pos;
            chair.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(chair, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.5f, 0.06f, 0.5f), wood, true);
            Part(chair, "Back", PrimitiveType.Cube, new Vector3(0f, 0.7f, -0.24f), new Vector3(0.5f, 0.5f, 0.05f), wood);
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -0.2f : 0.2f);
                Part(chair, "LegF" + i, PrimitiveType.Cube, new Vector3(x, 0.23f, 0.2f), new Vector3(0.07f, 0.45f, 0.07f), wood, true);
                Part(chair, "LegB" + i, PrimitiveType.Cube, new Vector3(x, 0.23f, -0.2f), new Vector3(0.07f, 0.45f, 0.07f), wood, true);
            }
        }

        private static void BuildBench(Vector3 pos, float rotY, float length = 2f)
        {
            Material wood = TimberMat();

            GameObject bench = new GameObject("Bench");
            bench.transform.position = pos;
            bench.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(bench, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(length, 0.08f, 0.55f), wood, true);
            Part(bench, "LegA", PrimitiveType.Cube, new Vector3(-length * 0.5f + 0.2f, 0.22f, 0f), new Vector3(0.15f, 0.45f, 0.5f), wood, true);
            Part(bench, "LegB", PrimitiveType.Cube, new Vector3(length * 0.5f - 0.2f, 0.22f, 0f), new Vector3(0.15f, 0.45f, 0.5f), wood, true);
        }

        private static void BuildForge(Vector3 pos, float rotY = 0f)
        {
            Material stone = EnsureMaterial("Forge_Stone", new Color(0.3f, 0.28f, 0.26f));
            Material metal = EnsureMaterial("Forge_Metal", new Color(0.16f, 0.16f, 0.19f));
            Material ember = EnsureMaterial("Forge_Ember", new Color(1f, 0.35f, 0.08f), new Color(1f, 0.3f, 0.05f));
            Material coal = EnsureMaterial("Forge_Coal", new Color(0.06f, 0.06f, 0.08f));

            GameObject forge = new GameObject("Forge");
            forge.transform.position = pos;
            forge.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(forge, "StoneBase", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(2.4f, 1.1f, 1.6f), stone, true);
            Part(forge, "Hearth", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.3f), new Vector3(1.4f, 0.5f, 0.7f), metal, true);
            Part(forge, "EmberBox", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.72f), new Vector3(1.0f, 0.28f, 0.12f), ember);
            Part(forge, "Flue", PrimitiveType.Cylinder, new Vector3(-0.9f, 1.7f, -0.2f), new Vector3(0.35f, 1.6f, 0.35f), metal);
            Part(forge, "AnvilBase", PrimitiveType.Cube, new Vector3(1.3f, 0.45f, -0.4f), new Vector3(0.7f, 0.9f, 0.7f), stone, true);
            Part(forge, "Anvil", PrimitiveType.Cube, new Vector3(1.3f, 0.95f, -0.4f), new Vector3(0.55f, 0.35f, 0.35f), metal);
            Part(forge, "CoalA", PrimitiveType.Sphere, new Vector3(-0.6f, 0.25f, -0.5f), new Vector3(0.8f, 0.5f, 0.8f), coal);
            Part(forge, "CoalB", PrimitiveType.Sphere, new Vector3(-0.35f, 0.2f, -0.7f), new Vector3(0.55f, 0.4f, 0.55f), coal);
            Part(forge, "CoalC", PrimitiveType.Sphere, new Vector3(-0.75f, 0.18f, -0.75f), new Vector3(0.5f, 0.35f, 0.5f), coal);

            GameObject lightGO = new GameObject("Light");
            lightGO.transform.SetParent(forge.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1.5f, 0.65f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 7f;
            l.intensity = 1.8f;
            l.color = new Color(1f, 0.45f, 0.15f);
        }

        private static void BuildWeaponRack(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();
            Material metal = EnsureMaterial("Forge_Metal", new Color(0.16f, 0.16f, 0.19f));
            Material blade = EnsureMaterial("Blade_Metal", new Color(0.65f, 0.7f, 0.75f));

            GameObject rack = new GameObject("WeaponRack");
            rack.transform.position = pos;
            rack.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(rack, "PostL", PrimitiveType.Cube, new Vector3(-1.1f, 1.1f, 0f), new Vector3(0.14f, 2.2f, 0.14f), wood, true);
            Part(rack, "PostR", PrimitiveType.Cube, new Vector3(1.1f, 1.1f, 0f), new Vector3(0.14f, 2.2f, 0.14f), wood, true);
            Part(rack, "Cross", PrimitiveType.Cube, new Vector3(0f, 1.8f, 0f), new Vector3(2.34f, 0.1f, 0.12f), wood);
            Part(rack, "SwordBlade", PrimitiveType.Cube, new Vector3(0f, 1.35f, 0f), new Vector3(0.1f, 0.9f, 0.06f), blade);
            Part(rack, "SwordGuard", PrimitiveType.Cube, new Vector3(0f, 1.35f, 0f), new Vector3(0.3f, 0.06f, 0.08f), metal);
            Part(rack, "AxeHead", PrimitiveType.Cube, new Vector3(-0.85f, 1.3f, 0f), new Vector3(0.55f, 0.35f, 0.08f), metal);
            Part(rack, "AxeHandle", PrimitiveType.Cube, new Vector3(-0.85f, 1.15f, 0f), new Vector3(0.08f, 0.9f, 0.08f), wood);
            Part(rack, "SpearTip", PrimitiveType.Cube, new Vector3(0.85f, 1.42f, 0f), new Vector3(0.08f, 0.5f, 0.08f), blade);
            Part(rack, "SpearShaft", PrimitiveType.Cube, new Vector3(0.85f, 1.15f, 0f), new Vector3(0.07f, 0.95f, 0.07f), wood);
        }

        private static void BuildFirewood(Vector3 pos, float rotY = 0f, float s = 1f)
        {
            Material wood = TimberMat();
            Material metal = EnsureMaterial("Forge_Metal", new Color(0.16f, 0.16f, 0.19f));

            GameObject stack = new GameObject("Firewood");
            stack.transform.position = pos;
            stack.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(stack, "LogA", PrimitiveType.Cylinder, new Vector3(-0.5f * s, 0.18f * s, 0f), new Vector3(0.35f * s, 0.34f * s, 0.35f * s), wood, true);
            Part(stack, "LogB", PrimitiveType.Cylinder, new Vector3(0.1f * s, 0.18f * s, 0.1f * s), new Vector3(0.35f * s, 0.34f * s, 0.35f * s), wood, true);
            Part(stack, "LogC", PrimitiveType.Cylinder, new Vector3(0.6f * s, 0.18f * s, -0.05f * s), new Vector3(0.35f * s, 0.34f * s, 0.35f * s), wood, true);
            Part(stack, "LogD", PrimitiveType.Cylinder, new Vector3(0.05f * s, 0.42f * s, -0.2f * s), new Vector3(0.35f * s, 0.3f * s, 0.35f * s), wood, true);
            Part(stack, "AxeHandle", PrimitiveType.Cube, new Vector3(-1.0f * s, 0.75f * s, 0.15f * s), new Vector3(0.07f * s, 0.8f * s, 0.07f * s), wood);
            Part(stack, "AxeHead", PrimitiveType.Cube, new Vector3(-1.0f * s, 1.18f * s, 0.15f * s), new Vector3(0.35f * s, 0.22f * s, 0.08f * s), metal);
        }

        private static void BuildWashingLine(Vector3 pos, float rotY, float length = 4f)
        {
            Material wood = TimberMat();
            Material cloth = EnsureMaterial("Wash_Cloth", new Color(0.8f, 0.82f, 0.85f));

            GameObject line = new GameObject("WashingLine");
            line.transform.position = pos;
            line.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(line, "PostA", PrimitiveType.Cube, new Vector3(-length * 0.5f, 1.2f, 0f), new Vector3(0.1f, 2.4f, 0.1f), wood, true);
            Part(line, "PostB", PrimitiveType.Cube, new Vector3(length * 0.5f, 1.2f, 0f), new Vector3(0.1f, 2.4f, 0.1f), wood, true);
            for (int i = 0; i < 3; i++)
            {
                float x = -length * 0.25f + length * 0.25f * i;
                Part(line, "Shirt" + i, PrimitiveType.Cube, new Vector3(x, 1.25f, 0.05f), new Vector3(0.5f, 0.6f, 0.05f), cloth);
                Part(line, "Leg" + i, PrimitiveType.Cube, new Vector3(x + 0.12f, 1.15f, 0.05f), new Vector3(0.35f, 0.45f, 0.05f), cloth);
            }
        }

        private static void BuildFishRack(Vector3 pos, float rotY)
        {
            Material wood = TimberMat();
            Material fish = EnsureMaterial("Fish_Skin", new Color(0.55f, 0.62f, 0.68f));

            GameObject rack = new GameObject("FishRack");
            rack.transform.position = pos;
            rack.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Part(rack, "PostL", PrimitiveType.Cube, new Vector3(-1.2f, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), wood, true);
            Part(rack, "PostR", PrimitiveType.Cube, new Vector3(1.2f, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), wood, true);
            Part(rack, "BarA", PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), new Vector3(2.4f, 0.08f, 0.08f), wood);
            Part(rack, "BarB", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(2.4f, 0.08f, 0.08f), wood);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.9f + 0.6f * i;
                Part(rack, "FishA" + i, PrimitiveType.Cube, new Vector3(x, 1.28f, 0.1f), new Vector3(0.4f, 0.1f, 0.05f), fish);
                Part(rack, "FishB" + i, PrimitiveType.Cube, new Vector3(x + 0.2f, 0.98f, 0.1f), new Vector3(0.34f, 0.1f, 0.05f), fish);
            }
        }
    }
}