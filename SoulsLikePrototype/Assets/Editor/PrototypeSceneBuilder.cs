using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Builds the open-world prototype from primitives (surface area of the game).
    /// One persistent overworld scene holds the terrain, ocean, the Sea-God Shrine
    /// arena landmark, steed, player, camera, HUD and the streaming manager. The
    /// partial siblings in this folder add the zone scenes, menus and build settings.
    /// Run it from: SoulsLike -> Build Prototype Scene
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SoulsOverworld.unity";
        private const string CoastScenePath = "Assets/Scenes/Zones/Coast_South.unity";
        private const string AshenScenePath = "Assets/Scenes/Zones/Ashen_Peak.unity";
        private const int PlayerLayerIdx = 10;
        private const int EnemyLayerIdx = 11;

        // Region layout: the town sits at the origin, the Sea-God Shrine headland
        // recedes far to the north up the great road, and Ashen Peak smoulders on the
        // eastern horizon. The coast zone is authored at the world coordinates it loads
        // into (south of town), so it needs no offset.
        private static readonly Vector3 ShrineOffset = new Vector3(0f, 1.1f, 230f);
        private static readonly Vector3 TownSpawn = new Vector3(0f, 0f, 10f);
        private static readonly Vector3 AshenZoneOffset = new Vector3(150f, 0f, 40f);

        private static GameObject player;
        private static PlayerController playerController;
        private static PlayerHealth playerHealth;
        private static PlayerCombat playerCombat;
        private static LockOnController lockOn;
        private static Sprite whiteSprite;

        // ---------------------------------------------------------------- entry point

        [MenuItem("SoulsLike/Build Prototype Scene")]
        public static void Build()
        {
            EnsureLayers();
            CreateWhiteSprite();

            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            DestroyDefaultRoots(scene);

            BuildWorldEnvironment();
            BuildStartingTown();
            BuildCountryside();
            BuildArena(ShrineOffset);
            BuildPlayer();
            BuildEnemy(new Vector3(44f, 0f, 36f));
            BuildArcher(new Vector3(16f, 0f, 82f));
            BuildGodBoss(ShrineOffset);
            BuildSeaAndWorldChange();
            BuildBonfire(ShrineOffset + new Vector3(-7f, 0f, 11f), "shrine", "Sea-God Shrine");
            BuildBonfire(new Vector3(0f, 0f, 30f), "town", "Shorehaven");
            BuildCamera();
            BuildHud();
            BuildGameManager();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(ScenePath)));
            EditorSceneManager.SaveScene(scene, ScenePath);

            BuildCoastSouthScene();
            BuildAshenPeakScene();
            ConfigureBuildSettings();

            AssetDatabase.Refresh();
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("SoulsLike",
                "Open world built.\n\n" +
                "WASD move   Shift sprint   Space jump   Shift+Space roll\n" +
                "M summon/dismount the spirit steed (Space = leap while riding)\n" +
                "Esc pause menu (Inventory / Items / Skills / Settings)\n" +
                "LMB light | Q heavy | RMB hold block (tap = parry)\n" +
                "L-Ctrl flask   C / middle-mouse lock-on\n" +
                "E open treasure chests / talk / bonfire   F crush god shards\n" +
                "You play the licensed Quaternius Animated Knight (CC0);\n" +
                "Sea Hounds + Tide Callers added. " +
                "You awake in Shorehaven. Walk the great road north past the\n" +
                "farmsteads and causeway to the Sea-God Shrine headland.\n" +
                "Kill the Tide Father -> crush its shard (F) -> Tidefall on R\n\n" +
                "Bonfires: Shorehaven + Drowned Shore + Tide Hollow (Coast_South) + Sea-God Shrine.\n" +
                "Full controls + asset guide in README.md", "Got it");
            }
        }

        private static void DestroyDefaultRoots(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.CompareTag("MainCamera") || root.GetComponent<Light>() != null)
                    Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- shared helpers

        private static void EnsureLayers()
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            if (layers.GetArrayElementAtIndex(PlayerLayerIdx).stringValue == string.Empty)
                layers.GetArrayElementAtIndex(PlayerLayerIdx).stringValue = "Player";
            if (layers.GetArrayElementAtIndex(EnemyLayerIdx).stringValue == string.Empty)
                layers.GetArrayElementAtIndex(EnemyLayerIdx).stringValue = "Enemy";

            tagManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(tagManager.targetObject);
        }

        private static void CreateWhiteSprite()
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        }

        private static Material EnsureMaterial(string name, Color albedo, Color? emission = null)
        {
            string path = "Assets/Materials/" + name + ".mat";
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), path)))
                return AssetDatabase.LoadAssetAtPath<Material>(path);

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = albedo;
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void SetPrivateField(Component target, string field, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null) return;

            if (prop.propertyType == SerializedPropertyType.Float) prop.floatValue = value;
            else if (prop.propertyType == SerializedPropertyType.Integer) prop.intValue = Mathf.RoundToInt(value);

            so.ApplyModifiedProperties();
        }

        private static void AddMesh(GameObject go, PrimitiveType type, Material mat, Vector3 scale)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);

            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.localScale = scale;
        }

        private static GameObject Box(string name, Vector3 scale, Vector3 position, Material mat, Transform parent = null, bool solid = false)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            AddMesh(go, PrimitiveType.Cube, mat, scale);
            go.transform.position = position;

            if (solid)
            {
                // localScale already scales the collider; a (1,1,1) size matches the mesh exactly.
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.size = Vector3.one;
            }
            return go;
        }

        private static void Sphere(string name, float radius, Vector3 position, Material mat, bool solid = false)
        {
            GameObject go = new GameObject(name);
            AddMesh(go, PrimitiveType.Sphere, mat, Vector3.one * (radius * 2f));
            go.transform.position = position;

            if (solid)
            {
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.radius = radius;
            }
        }

        // ---------------------------------------------------------------- overworld environment

        private static void BuildWorldEnvironment()
        {
            Material groundMat = EnsureMaterial("Stone_Dark", new Color(0.20f, 0.20f, 0.23f));
            Material grassMat  = EnsureMaterial("Field_Grass", new Color(0.30f, 0.38f, 0.27f));
            Material sandMat   = EnsureMaterial("Shore_Sand", new Color(0.55f, 0.50f, 0.37f));
            Material emberMat  = EnsureMaterial("Ember_Glow", new Color(1f, 0.4f, 0.08f), new Color(1f, 0.35f, 0.05f));
            Material flameMat  = EnsureMaterial("Flame", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f));

            // One continuous terrain slab (solid) so streamed cells always sit on ground.
            // Sized for the proper first region: Shorehaven to the distant shrine headland.
            Box("WorldGround", new Vector3(520f, 1f, 500f), new Vector3(60f, -0.5f, 20f), groundMat, null, true);

            // Visual tint slabs floating just above the collider (no physics).
            Box("GrassTint", new Vector3(300f, 0.05f, 220f), new Vector3(30f, 0.02f, 100f), grassMat);
            Box("SandTint", new Vector3(180f, 0.05f, 90f), new Vector3(0f, 0.02f, -50f), sandMat);

            // Distant Ashen Peak landmark - always visible on the eastern horizon.
            BuildAshenPeakVisual(new Vector3(235f, 0f, 40f), emberMat);

            // Runtime day/night cycle (see DayNightController) owns the sky, sun,
            // moon, ambient and fog. The lights here are just editor-time placeholders.
            GameObject sun = new GameObject("Sun");
            Light sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 0.9f;
            sunLight.color = new Color(1f, 0.94f, 0.82f);
            sunLight.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -40f, 0f);

            GameObject moon = new GameObject("Moon");
            Light moonLight = moon.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.intensity = 0.05f;
            moonLight.color = new Color(0.7f, 0.8f, 1f);
            moonLight.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(-40f, 140f, 0f);

            GameObject dayNight = new GameObject("DayNight");
            DayNightController dnc = dayNight.AddComponent<DayNightController>();
            dnc.sun = sunLight;
            dnc.moon = moonLight;

            // Waypoint braziers beside the causeway and along the east road.
            BuildBrazier(new Vector3(-5f, 0f, 196f), flameMat);
            BuildBrazier(new Vector3(5f, 0f, 196f), flameMat);
            BuildBrazier(new Vector3(80f, 0f, 8f), flameMat);
            BuildBrazier(new Vector3(130f, 0f, -4f), flameMat);

            // The great road north from Shorehaven to the Sea-God Shrine headland.
            BuildRoadStrip(new Vector3(0f, 0f, 90f), new Vector3(6f, 0.02f, 150f));
            BuildRoadStrip(new Vector3(0f, 0f, 180f), new Vector3(6f, 0.02f, 30f));
            BuildRoadStrip(new Vector3(0f, 0f, -12f), new Vector3(6f, 0.02f, 20f));

            // The east road out toward Ashen Peak (a future fire-god slice).
            BuildRoadStrip(new Vector3(90f, 0f, 0f), new Vector3(160f, 0.02f, 5f));
            BuildRoadStrip(new Vector3(20f, 0f, 26f), new Vector3(34f, 0.02f, 5f));

            // Scattered woodland across the plains and foothills.
            BuildTree(new Vector3(-120f, 0f, 60f), 1.1f);
            BuildTree(new Vector3(-110f, 0f, 80f), 0.9f);
            BuildTree(new Vector3(-100f, 0f, 120f), 1.2f);
            BuildTree(new Vector3(-130f, 0f, 150f), 0.85f);
            BuildTree(new Vector3(-90f, 0f, 140f), 1.05f);
            BuildTree(new Vector3(-70f, 0f, 100f), 0.9f);
            BuildTree(new Vector3(-80f, 0f, 170f), 1.1f);
            BuildTree(new Vector3(80f, 0f, 160f), 0.95f);
            BuildTree(new Vector3(90f, 0f, 130f), 1.2f);
            BuildTree(new Vector3(130f, 0f, 110f), 0.85f);
            BuildTree(new Vector3(110f, 0f, 180f), 1.05f);
            BuildTree(new Vector3(140f, 0f, 150f), 0.9f);
            BuildTree(new Vector3(-40f, 0f, 190f), 0.9f);
            BuildTree(new Vector3(-50f, 0f, 210f), 1.0f);
            BuildTree(new Vector3(150f, 0f, 60f), 0.95f);
            BuildTree(new Vector3(170f, 0f, 90f), 1.1f);

            // The old churchyard west of the town walls.
            BuildGrave(new Vector3(-52f, 0f, 24f));
            BuildGrave(new Vector3(-58f, 0f, 28f), -8f);
            BuildGrave(new Vector3(-64f, 0f, 22f), 4f);
            BuildGrave(new Vector3(-56f, 0f, 34f), -5f);
            BuildGrave(new Vector3(-62f, 0f, 30f), 10f);

            // Fallen wayshrines line the great road north, souls pillars of the old kingdom.
            BuildRuinedColumn(new Vector3(14f, 0f, 62f), 2.6f);
            BuildRuinedColumn(new Vector3(-14f, 0f, 96f), 3.4f);
            BuildRuinedColumn(new Vector3(10f, 0f, 130f), 2.2f);
            BuildRuinedColumn(new Vector3(-11f, 0f, 168f), 3.0f);
            BuildStatue(new Vector3(0f, 0f, 140f), 90f);
            BuildStatue(new Vector3(44f, 0f, 2f), 180f);
            BuildStatue(new Vector3(140f, 0f, 30f), 270f);

            // Buried treasure scattered around the overworld.
            BuildChest(new Vector3(96f, 0f, 172f), 120, "Open the ruined cache");
            BuildChest(new Vector3(-118f, 0f, 140f), 90, "Open the overgrown cache");
            BuildChest(new Vector3(170f, 0f, 80f), 100, "Open the traveller's chest");
        }

        private static void BuildAshenPeakVisual(Vector3 center, Material emberMat)
        {
            Material ashMat = EnsureMaterial("Ashen_Rock", new Color(0.16f, 0.14f, 0.12f));
            // Base and mid slabs are solid so the landmark reads as real terrain the
            // player has to walk around (colliders match the stepped visible silhouette).
            Box("AshenPeak_Base", new Vector3(32f, 14f, 32f), center + new Vector3(0f, 7f, 6f), ashMat, null, true);
            Box("AshenPeak_Mid",  new Vector3(20f, 10f, 20f), center + new Vector3(0f, 19f, 5f), ashMat, null, true);
            Box("AshenPeak_Top",  new Vector3(10f, 8f, 10f),  center + new Vector3(0f, 28f, 3f), ashMat);
            Box("AshenPeak_Core", new Vector3(3f, 3f, 3f),    center + new Vector3(0f, 33f, 2f), emberMat);

            GameObject glow = new GameObject("AshenPeak_Glow");
            glow.transform.position = center + new Vector3(0f, 33f, 2f);
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 45f;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.35f, 0.05f);
        }

        private static void BuildBrazier(Vector3 pos, Material flameMat)
        {
            Material baseMat = EnsureMaterial("Brazier_Base", new Color(0.12f, 0.12f, 0.14f));

            GameObject brazier = new GameObject("Brazier");
            AddMesh(brazier, PrimitiveType.Cylinder, baseMat, new Vector3(0.6f, 0.4f, 0.6f));
            brazier.transform.position = pos + Vector3.up * 0.2f;

            GameObject flame = new GameObject("FlameCone");
            AddMesh(flame, PrimitiveType.Cube, flameMat, new Vector3(0.25f, 0.5f, 0.25f));
            flame.transform.position = brazier.transform.position + Vector3.up * 0.45f;

            GameObject light = new GameObject("Light");
            light.transform.position = flame.transform.position + Vector3.up * 0.2f;
            Light l = light.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 2.2f;
            l.color = new Color(1f, 0.6f, 0.2f);
        }

        // ---------------------------------------------------------------- Shorehaven (starting town)

        private static void BuildStartingTown()
        {
            Material flameMat = EnsureMaterial("Flame", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f));

            // Plaza: the fountain stands over the town bonfire's rest, and the hero
            // wakes a few paces south of it.
            BuildFountain(new Vector3(0f, 0f, 16f));

            // Ring of houses around the plaza (door faces the square).
            BuildHouse(new Vector3(-20f, 0f, 4f), 90f, 0);
            BuildHouse(new Vector3(20f, 0f, 4f), -90f, 1);
            BuildHouse(new Vector3(-20f, 0f, 24f), 90f, 2);
            BuildHouse(new Vector3(20f, 0f, 24f), -90f, 3);
            BuildHouse(new Vector3(0f, 0f, 38f), 180f, 1);
            BuildHouse(new Vector3(0f, 0f, -6f), 0f, 2);

            // Outer ring of cottages pushing the town out.
            BuildHouse(new Vector3(-34f, 0f, 12f), 0f, 3);
            BuildHouse(new Vector3(34f, 0f, 12f), 180f, 0);
            BuildHouse(new Vector3(-30f, 0f, -14f), 90f, 1);
            BuildHouse(new Vector3(28f, 0f, -14f), -90f, 2);
            BuildHouse(new Vector3(-8f, 0f, 46f), 180f, 0);
            BuildHouse(new Vector3(10f, 0f, 46f), 180f, 3);

            // The church tower crowns the north-east corner of the settlement.
            BuildChurchTower(new Vector3(34f, 0f, 32f));
            BuildFenceSegment(new Vector3(44f, 0f, 34f), 90f, 18f);
            BuildFenceSegment(new Vector3(34f, 0f, 44f), 0f, 16f);

            // A tavern on the south side, tucked between cottages.
            BuildHouse(new Vector3(30f, 0f, -4f), -90f, 1);
            BuildBarrel(new Vector3(24f, 0f, -7f));
            BuildBarrel(new Vector3(28f, 0f, -9f));
            BuildBarrel(new Vector3(26f, 0f, -11f));
            BuildChest(new Vector3(36f, 0f, -12f), 60, "Open the storehouse");
            BuildCrate(new Vector3(22f, 0f, -10f), 1.2f);

            // Market stalls facing the plaza, flanked by stacked goods.
            BuildMarketStall(new Vector3(-11f, 0f, 6f), 180f);
            BuildMarketStall(new Vector3(11f, 0f, 6f), 180f);
            BuildBarrel(new Vector3(-8f, 0f, 4f));
            BuildBarrel(new Vector3(8f, 0f, 4f));
            BuildCrate(new Vector3(-14f, 0f, 4f), 0.8f);
            BuildCrate(new Vector3(14f, 0f, 4f), 0.8f);

            // Lamp-lit streets.
            BuildLampPost(new Vector3(0f, 0f, 8f));
            BuildLampPost(new Vector3(0f, 0f, 22f));
            BuildLampPost(new Vector3(-6f, 0f, 28f));
            BuildLampPost(new Vector3(6f, 0f, 28f));
            BuildLampPost(new Vector3(-3f, 0f, 34f));
            BuildLampPost(new Vector3(3f, 0f, 34f));
            BuildLampPost(new Vector3(-24f, 0f, 14f));
            BuildLampPost(new Vector3(24f, 0f, 14f));

            // The folk of Shorehaven gather in the square.
            BuildVillager(new Vector3(-4f, 0f, 26f), 0f, 1);
            BuildVillager(new Vector3(7f, 0f, 24f), 0f, 2);
            BuildVillager(new Vector3(15f, 0f, 30f), 0f, 0);
            BuildVillager(new Vector3(-15f, 0f, 16f), 0f, 3);
            BuildVillager(new Vector3(0f, 0f, 34f), 180f, 1);
            BuildVillager(new Vector3(22f, 0f, 16f), 0f, 2);
            BuildVillager(new Vector3(-26f, 0f, 20f), 0f, 0);
            BuildVillager(new Vector3(8f, 0f, 40f), 180f, 3);

            // ---- Blacksmith: smithy, glowing forge and the wares in front. ----
            BuildHouse(new Vector3(40f, 0f, -12f), 0f, 0);
            BuildForge(new Vector3(42f, 0f, -4f), 180f);
            BuildWeaponRack(new Vector3(38f, 0f, -5f), 180f);
            BuildBarrel(new Vector3(45f, 0f, -8f));
            BuildBarrel(new Vector3(35f, 0f, -8f));
            BuildCrate(new Vector3(41f, 0f, -7f), 0.8f);

            // ---- Tavern al-fresco: tables and chairs beside the door. ----
            BuildTable(new Vector3(24f, 0f, -1f), 90f, 2.2f);
            BuildChair(new Vector3(22.2f, 0f, -1f), 180f);
            BuildChair(new Vector3(25.8f, 0f, -1f), 0f);
            BuildTable(new Vector3(35f, 0f, 2f), 0f, 1.8f);
            BuildChair(new Vector3(35f, 0f, 0.4f), 0f);
            BuildChair(new Vector3(35f, 0f, 3.6f), 180f);
            BuildBarrel(new Vector3(27f, 0f, -6f));
            BuildCrate(new Vector3(29f, 0f, -6f), 0.8f);

            // ---- Market food table with the day's crates. ----
            BuildTable(new Vector3(-16f, 0f, 8f), 180f, 2.4f);
            BuildCrate(new Vector3(-19f, 0f, 7f), 0.8f);
            BuildCrate(new Vector3(-13f, 0f, 7f), 0.8f);

            // ---- Harbour: pier, beached boats, drying racks and dock stores. ----
            BuildPier(new Vector3(0f, 0f, -16f), 0f, 18f);
            BuildBoat(new Vector3(11f, 0f, -18f), 20f);
            BuildBoat(new Vector3(-12f, 0f, -17f), -30f);
            BuildFishRack(new Vector3(-16f, 0f, -12f), 0f);
            BuildFishRack(new Vector3(16f, 0f, -13f), 0f);
            BuildBarrel(new Vector3(-4f, 0f, -13f));
            BuildBarrel(new Vector3(5f, 0f, -13f));
            BuildCrate(new Vector3(-1f, 0f, -12f), 1.1f);
            BuildCrate(new Vector3(3f, 0f, -14f), 0.9f);
            BuildCrate(new Vector3(8f, 0f, -12f), 0.8f);

            // ---- Home comforts: firewood by the doors, washing out the back. ----
            BuildFirewood(new Vector3(-24f, 0f, 6f), 90f, 1f);
            BuildFirewood(new Vector3(31f, 0f, 18f), 0f, 0.8f);
            BuildFirewood(new Vector3(6f, 0f, 44f), 0f, 0.9f);
            BuildWashingLine(new Vector3(-33f, 0f, -13f), 0f, 4f);
            BuildWashingLine(new Vector3(30f, 0f, 40f), 90f, 3.5f);

            // ---- Church benches in the yard. ----
            BuildBench(new Vector3(37f, 0f, 38f), 0f, 2f);
            BuildBench(new Vector3(43f, 0f, 38f), 0f, 2f);

            // Braziers guard the north gate where the great road leaves town.
            BuildBrazier(new Vector3(-3f, 0f, 44f), flameMat);
            BuildBrazier(new Vector3(3f, 0f, 44f), flameMat);
        }

        // ---------------------------------------------------------------- countryside

        private static void BuildCountryside()
        {
            // A farmstead amid hedged fields off the great road.
            BuildBarn(new Vector3(55f, 0f, 50f), -25f);
            BuildFenceSegment(new Vector3(68f, 0f, 40f), 90f, 22f);
            BuildFenceSegment(new Vector3(44f, 0f, 66f), 90f, 26f);
            BuildHedge(new Vector3(32f, 0f, 42f), 36f);
            BuildHedge(new Vector3(32f, 0f, 66f), 36f);
            BuildHedge(new Vector3(20f, 0f, 54f), 26f);
            BuildHedge(new Vector3(44f, 0f, 84f), 40f);
            BuildBarrel(new Vector3(60f, 0f, 52f));
            BuildBarrel(new Vector3(63f, 0f, 48f));
            BuildChest(new Vector3(64f, 0f, 46f), 80, "Open the farmhouse chest");

            // A second stead south-west of the river.
            BuildBarn(new Vector3(-58f, 0f, 140f), 30f);
            BuildHedge(new Vector3(-74f, 0f, 128f), 44f);
            BuildHedge(new Vector3(-74f, 0f, 152f), 44f);
            BuildHedge(new Vector3(-42f, 0f, 140f), 30f);

            // A stream crosses under a stone bridge where the road turns for the shrine.
            BuildStream(new Vector3(0f, 0f, 115f), 0f, 70f);
            BuildStoneBridge(new Vector3(0f, 0f, 115f), 90f, 8f);

            // Hedged field-rows east of the river.
            BuildHedge(new Vector3(40f, 0f, 108f), 36f);
            BuildHedge(new Vector3(40f, 0f, 132f), 36f);
            BuildHedge(new Vector3(60f, 0f, 120f), 40f);

            // Wind-scarred trees gather where the east road heads for the peak.
            BuildDeadTree(new Vector3(182f, 0f, 18f));
            BuildDeadTree(new Vector3(196f, 0f, 34f));
            BuildDeadTree(new Vector3(190f, 0f, 56f));
            BuildDeadTree(new Vector3(206f, 0f, 8f));
        }

        // ---------------------------------------------------------------- the shrine headland arena

        private static void BuildArena(Vector3 offset)
        {
            Material wallMat   = EnsureMaterial("Stone_Wall", new Color(0.13f, 0.13f, 0.16f));
            Material pillarMat = EnsureMaterial("Pillar", new Color(0.24f, 0.22f, 0.26f));
            Material flameMat  = EnsureMaterial("Flame", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f));
            Material runeMat   = EnsureMaterial("Rune_Glow", new Color(0.2f, 0.7f, 1f), new Color(0.3f, 0.9f, 1f));
            Material obsidian  = EnsureMaterial("Obsidian", new Color(0.08f, 0.08f, 0.11f));

            Box("Ground", new Vector3(32f, 0.2f, 32f), offset + new Vector3(0f, -0.1f, 0f), wallMat, null, true);

            // Walls with 6-wide gate gaps on every side so the open world is reachable.
            float half = 15.5f;
            Box("Wall_N_L", new Vector3(13f, 5f, 0.5f), offset + new Vector3(-9.5f, 2.5f, -half), wallMat, null, true);
            Box("Wall_N_R", new Vector3(13f, 5f, 0.5f), offset + new Vector3(9.5f, 2.5f, -half), wallMat, null, true);
            Box("Wall_S_L", new Vector3(13f, 5f, 0.5f), offset + new Vector3(-9.5f, 2.5f, half), wallMat, null, true);
            Box("Wall_S_R", new Vector3(13f, 5f, 0.5f), offset + new Vector3(9.5f, 2.5f, half), wallMat, null, true);
            Box("Wall_E_L", new Vector3(0.5f, 5f, 13f), offset + new Vector3(half, 2.5f, -9.5f), wallMat, null, true);
            Box("Wall_E_R", new Vector3(0.5f, 5f, 13f), offset + new Vector3(half, 2.5f, 9.5f), wallMat, null, true);
            Box("Wall_W_L", new Vector3(0.5f, 5f, 13f), offset + new Vector3(-half, 2.5f, -9.5f), wallMat, null, true);
            Box("Wall_W_R", new Vector3(0.5f, 5f, 13f), offset + new Vector3(-half, 2.5f, 9.5f), wallMat, null, true);

            Vector3[] pillarSpots =
            {
                new Vector3(-8f, 1.5f, -2f), new Vector3(9f, 1.5f, -9f),
                new Vector3(-10f, 1.5f, 9f), new Vector3(10f, 1.5f, 1f)
            };
            foreach (Vector3 spot in pillarSpots)
            {
                GameObject pillar = new GameObject("Pillar");
                AddMesh(pillar, PrimitiveType.Cylinder, pillarMat, new Vector3(1f, 3f, 1f));
                pillar.transform.position = offset + spot;

                CapsuleCollider cap = pillar.AddComponent<CapsuleCollider>();
                cap.height = 1f;
                cap.radius = 0.5f;
            }

            BuildShrineApproach(offset);

            // Tide-rune circle etched into the floor (visual only).
            Box("RuneRing_X", new Vector3(16f, 0.02f, 0.35f), offset + new Vector3(0f, 0.012f, 0f), runeMat);
            Box("RuneRing_Z", new Vector3(0.35f, 0.02f, 16f), offset + new Vector3(0f, 0.012f, 0f), runeMat);
            Box("RuneInner", new Vector3(7f, 0.02f, 0.25f), offset + new Vector3(0f, 0.014f, 0f), runeMat);
            Box("RuneInner2", new Vector3(0.25f, 0.02f, 7f), offset + new Vector3(0f, 0.014f, 0f), runeMat);

            // Sentinel statues turn to watch the center.
            BuildStatue(offset + new Vector3(11f, 0f, 11f), 225f, 0.85f);
            BuildStatue(offset + new Vector3(-11f, 0f, 11f), 135f, 0.85f);
            BuildStatue(offset + new Vector3(11f, 0f, -11f), 315f, 0.85f);
            BuildStatue(offset + new Vector3(-11f, 0f, -11f), 45f, 0.85f);

            // The Tide Father's empty throne against the south wall.
            BuildThrone(offset + new Vector3(12f, 0f, 14.6f), 180f);

            BuildBrazier(offset + new Vector3(-12f, 0f, -12f), flameMat);
            BuildBrazier(offset + new Vector3(12f, 0f, 12f), flameMat);
            BuildBrazier(offset + new Vector3(8f, 0f, -13f), flameMat);
            BuildBrazier(offset + new Vector3(-8f, 0f, 13f), flameMat);

            // Offerings stashed in the shrine corners.
            BuildChest(offset + new Vector3(-13f, 0f, -13f), 150, "Open the shrine offering");
            BuildChest(offset + new Vector3(12f, 0f, -10f), 100, "Open the drowned pouch");
        }

        /// <summary>The raised causeway, gate and carved steps leading up to the headland.</summary>
        private static void BuildShrineApproach(Vector3 offset)
        {
            // Everything here stands on the plain, so only the horizontal part of the
            // shrine offset applies; the arena floor itself sits ~1.1 above the ground.
            Vector3 off = new Vector3(offset.x, 0f, offset.z);

            Material obsidian  = EnsureMaterial("Obsidian", new Color(0.08f, 0.08f, 0.11f));
            Material runeMat   = EnsureMaterial("Rune_Glow", new Color(0.2f, 0.7f, 1f), new Color(0.3f, 0.9f, 1f));

            // The great road ends at a chasm bridged by a raised causeway.
            Box("Causeway", new Vector3(8f, 0.5f, 22f), off + new Vector3(0f, 0.25f, 186f), obsidian, null, true);

            // Six wide steps carry the pilgrim from the causeway up to the headland
            // floor (which sits ~1.1 above the plain, at the top of this ramp).
            float stepY = 0.1f;
            for (int i = 0; i < 6; i++)
            {
                float zc = 198.4f + i * 3.2f;
                if (i == 5) zc = 213.6f;
                Box("ShrineStep" + (i + 1), new Vector3(7f, 0.2f, 3.2f), off + new Vector3(0f, stepY, zc), obsidian, null, true);
                stepY += 0.2f;
            }

            // Rune-lit gate pillars flanking the southern entrance (planted on the floor).
            Box("GateL", new Vector3(1.4f, 6f, 1.4f), off + new Vector3(-3.5f, 4.2f, 216.5f), obsidian, null, true);
            Box("GateR", new Vector3(1.4f, 6f, 1.4f), off + new Vector3(3.5f, 4.2f, 216.5f), obsidian, null, true);
            Box("GateLintel", new Vector3(9f, 0.8f, 1.6f), off + new Vector3(0f, 7.6f, 216.5f), obsidian, null, true);
            Box("GateRuneL", new Vector3(1.5f, 0.15f, 0.1f), off + new Vector3(-3.5f, 5.6f, 215.85f), runeMat);
            Box("GateRuneR", new Vector3(1.5f, 0.15f, 0.1f), off + new Vector3(3.5f, 5.6f, 215.85f), runeMat);

            // Cliff rocks where the headland falls away to the sea-battered slopes.
            BuildCliffRocks(off + new Vector3(-16f, 0f, 6f), 0.8f);
            BuildCliffRocks(off + new Vector3(16f, 0f, 6f), 0.8f);
            BuildCliffRocks(off + new Vector3(-14f, 0f, 195f), 0.7f);
            BuildCliffRocks(off + new Vector3(14f, 0f, 195f), 0.7f);
        }

        // ---------------------------------------------------------------- player + steed

        private static void BuildPlayer()
        {
            player = new GameObject("Player");
            player.tag = "Player";
            player.layer = PlayerLayerIdx;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 1f, 0f);

            playerHealth = player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerStamina>();
            playerCombat = player.AddComponent<PlayerCombat>();
            playerController = player.AddComponent<PlayerController>();
            lockOn = player.AddComponent<LockOnController>();
            player.AddComponent<HitStop>();
            player.AddComponent<SoulWallet>();
            player.AddComponent<PlayerProgression>();
            player.AddComponent<ShardSystem>();
            player.AddComponent<PlayerMount>();

            SetPrivateField(playerHealth, "maxHealth", 400f);

            // On-foot look: the hero under one Rider root so the steed can hide it.
            // The licensed Quaternius knight replaces the primitive Banshee kit.
            GameObject rider = new GameObject("Rider");
            rider.transform.SetParent(player.transform, false);
            if (!BuildKnightPlayerRider(rider.transform))
                BuildFemaleRider(rider.transform);

            BuildMountVisual();

            playerController.transform.position = TownSpawn;
        }

        private static void BuildMountVisual()
        {
            Material mountMat = EnsureMaterial("SpiritSteed", new Color(0.55f, 0.85f, 0.95f), new Color(0.1f, 0.5f, 0.7f));

            GameObject mount = new GameObject("Mount");
            mount.transform.SetParent(player.transform, false);

            GameObject mBody = new GameObject("Body");
            mBody.transform.SetParent(mount.transform, false);
            mBody.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            AddMesh(mBody, PrimitiveType.Cube, mountMat, new Vector3(1.1f, 0.55f, 0.9f));

            GameObject mNeck = new GameObject("Neck");
            mNeck.transform.SetParent(mount.transform, false);
            mNeck.transform.localPosition = new Vector3(0f, 1.75f, 0.55f);
            AddMesh(mNeck, PrimitiveType.Cube, mountMat, new Vector3(0.35f, 0.7f, 0.35f));

            GameObject mHead = new GameObject("Head");
            mHead.transform.SetParent(mount.transform, false);
            mHead.transform.localPosition = new Vector3(0f, 2.05f, 1.05f);
            AddMesh(mHead, PrimitiveType.Cube, mountMat, new Vector3(0.5f, 0.3f, 0.7f));

            GameObject mTail = new GameObject("Tail");
            mTail.transform.SetParent(mount.transform, false);
            mTail.transform.localPosition = new Vector3(0f, 1.25f, -0.85f);
            AddMesh(mTail, PrimitiveType.Cube, mountMat, new Vector3(0.25f, 0.1f, 0.7f));

            Vector3[] legOffsets =
            {
                new Vector3(-0.4f, 0f, 0.35f), new Vector3(0.4f, 0f, 0.35f),
                new Vector3(-0.4f, 0f, -0.35f), new Vector3(0.4f, 0f, -0.35f)
            };
            foreach (Vector3 off in legOffsets)
            {
                GameObject leg = new GameObject("Leg");
                leg.transform.SetParent(mount.transform, false);
                leg.transform.localPosition = new Vector3(off.x, 0.65f, off.z);
                AddMesh(leg, PrimitiveType.Cylinder, mountMat, new Vector3(0.22f, 0.7f, 0.22f));
            }

            GameObject glow = new GameObject("GlowLight");
            glow.transform.SetParent(mount.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 5f;
            l.intensity = 1.4f;
            l.color = new Color(0.5f, 0.85f, 1f);

            PlayerMount mountComp = player.GetComponent<PlayerMount>();
            mountComp.mountVisual = mount.transform;
            mountComp.onFootVisual = player.transform.Find("Rider");
            mount.SetActive(false);   // start on foot
        }

        // ---------------------------------------------------------------- enemies

        private static void BuildEnemy(Vector3 pos)
        {
            GameObject enemy = new GameObject("BloodKnight");
            enemy.layer = EnemyLayerIdx;

            CharacterController cc = enemy.AddComponent<CharacterController>();
            cc.height = 2.3f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 1.15f, 0f);

            Health health = enemy.AddComponent<Health>();
            SetPrivateField(health, "maxHealth", 450f);

            EnemyController ec = enemy.AddComponent<EnemyController>();
            ec.displayName = "Blood Knight";
            ec.isBoss = true;

            GameObject body = new GameObject("Body");
            body.transform.SetParent(enemy.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            body.layer = EnemyLayerIdx;
            AddMesh(body, PrimitiveType.Capsule, EnsureMaterial("Enemy_Material", new Color(0.38f, 0.08f, 0.1f), new Color(0.25f, 0.02f, 0.03f)), new Vector3(1f, 1.3f, 1f));
            CapsuleCollider bodyCol = body.AddComponent<CapsuleCollider>();
            bodyCol.height = 2f;
            bodyCol.radius = 0.5f;

            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(enemy.transform, false);
            weaponPivot.transform.localPosition = new Vector3(0.9f, 1.15f, 0.3f);
            weaponPivot.layer = EnemyLayerIdx;

            GameObject axe = new GameObject("Axe");
            axe.transform.SetParent(weaponPivot.transform, false);
            axe.transform.localPosition = new Vector3(1.2f, 0f, 0f);
            AddMesh(axe, PrimitiveType.Cube, EnsureMaterial("Axe_Material", new Color(0.6f, 0.65f, 0.7f)), new Vector3(2.4f, 0.1f, 0.32f));

            ec.weaponPivot = weaponPivot.transform;

            BuildKnightLook(enemy);
            enemy.transform.position = pos;
        }

        private static void BuildArcher(Vector3 pos)
        {
            GameObject archer = new GameObject("HollowArcher");
            archer.layer = EnemyLayerIdx;

            CharacterController cc = archer.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.95f, 0f);

            Health health = archer.AddComponent<Health>();
            SetPrivateField(health, "maxHealth", 180f);

            EnemyController ec = archer.AddComponent<EnemyController>();
            ec.displayName = "Hollow Archer";
            ec.isBoss = false;
            ec.isRanged = true;
            ec.soulValue = 30;
            ec.damage = 12f;
            ec.moveSpeed = 3f;
            ec.aggroRange = 14f;
            ec.deaggroRange = 22f;
            ec.windupTime = 0.8f;
            ec.activeTime = 0.15f;
            ec.recoveryTime = 0.7f;
            ec.attackCooldown = 2.6f;
            ec.projectileDamage = 14f;
            ec.preferredRange = 9f;
            ec.minEngageRange = 5f;

            GameObject body = new GameObject("Body");
            body.transform.SetParent(archer.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.layer = EnemyLayerIdx;
            AddMesh(body, PrimitiveType.Capsule, EnsureMaterial("Archer_Material", new Color(0.2f, 0.3f, 0.24f), new Color(0.03f, 0.1f, 0.06f)), new Vector3(0.8f, 1.1f, 0.8f));
            CapsuleCollider bodyCol = body.AddComponent<CapsuleCollider>();
            bodyCol.height = 2f;
            bodyCol.radius = 0.4f;

            GameObject drawPivot = new GameObject("WeaponPivot");
            drawPivot.transform.SetParent(archer.transform, false);
            drawPivot.transform.localPosition = new Vector3(0.6f, 1f, 0.3f);
            drawPivot.layer = EnemyLayerIdx;

            GameObject bow = new GameObject("Bow");
            bow.transform.SetParent(drawPivot.transform, false);
            bow.transform.localPosition = new Vector3(0.8f, 0f, 0f);
            AddMesh(bow, PrimitiveType.Cube, EnsureMaterial("Bow_Material", new Color(0.45f, 0.3f, 0.15f)), new Vector3(0.9f, 0.06f, 0.5f));
            ec.weaponPivot = drawPivot.transform;

            BuildArcherLook(archer);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(archer.transform, false);
            muzzle.transform.localPosition = new Vector3(0.7f, 1.1f, 0.9f);
            ec.projectileSpawn = muzzle.transform;

            GameObject proj = new GameObject("ArrowProjectile");
            proj.transform.SetParent(archer.transform, false);
            proj.layer = EnemyLayerIdx;
            proj.SetActive(false);
            Projectile.CreateVisual(proj);
            Projectile shot = proj.AddComponent<Projectile>();
            shot.hitMask = Layers.PlayerMask;
            ec.projectilePrefab = shot;

            archer.transform.position = pos;
        }

        // ---------------------------------------------------------------- god boss

        private static void BuildGodBoss(Vector3 offset)
        {
            GameObject boss = new GameObject("GodBoss_Sea");
            boss.layer = EnemyLayerIdx;

            CharacterController cc = boss.AddComponent<CharacterController>();
            cc.height = 3.1f;
            cc.radius = 0.55f;
            cc.center = new Vector3(0f, 1.55f, 0f);

            Health health = boss.AddComponent<Health>();
            SetPrivateField(health, "maxHealth", 1800f);

            GodBoss gb = boss.AddComponent<GodBoss>();
            gb.displayName = "Tide Father";
            gb.isBoss = true;
            gb.soulValue = 2500;
            gb.moveSpeed = 3f;
            gb.aggroRange = 20f;
            gb.deaggroRange = 30f;
            gb.damage = 34f;
            gb.attackRange = 3.1f;
            gb.windupTime = 0.9f;
            gb.activeTime = 0.3f;
            gb.recoveryTime = 0.9f;
            gb.attackCooldown = 2.4f;
            gb.lungeSpeed = 5f;
            gb.hitRange = 3.2f;
            gb.knockbackForce = 5f;
            gb.parryStaggerDuration = 2.2f;
            gb.enrageThreshold = 0.5f;
            gb.tidefallDamage = 60f;
            gb.tidefallRadius = 7f;
            gb.tidefallCooldown = 11f;
            gb.tidefallWindup = 1.2f;

            GameObject body = new GameObject("Body");
            body.transform.SetParent(boss.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            body.layer = EnemyLayerIdx;
            AddMesh(body, PrimitiveType.Capsule, EnsureMaterial("GodSea_Material", new Color(0.16f, 0.42f, 0.56f), new Color(0.05f, 0.25f, 0.4f)), new Vector3(1.5f, 1.6f, 1.5f));
            CapsuleCollider bodyCol = body.AddComponent<CapsuleCollider>();
            bodyCol.height = 2.8f;
            bodyCol.radius = 0.75f;

            GameObject weaponPivot = new GameObject("WeaponPivot");
            weaponPivot.transform.SetParent(boss.transform, false);
            weaponPivot.transform.localPosition = new Vector3(1.2f, 1.7f, 0.4f);
            weaponPivot.layer = EnemyLayerIdx;

            GameObject glaive = new GameObject("Glaive");
            glaive.transform.SetParent(weaponPivot.transform, false);
            glaive.transform.localPosition = new Vector3(1.4f, 0f, 0f);
            AddMesh(glaive, PrimitiveType.Cube, EnsureMaterial("Glaive_Material", new Color(0.55f, 0.65f, 0.72f)), new Vector3(2.8f, 0.12f, 0.16f));

            GameObject crown = new GameObject("Crown");
            crown.transform.SetParent(boss.transform, false);
            crown.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            AddMesh(crown, PrimitiveType.Cube, EnsureMaterial("GodSea_Crown", new Color(0.35f, 0.6f, 0.7f), new Color(0.15f, 0.5f, 0.65f)), new Vector3(0.9f, 0.18f, 0.9f));

            // Tidal cloak, pauldrons, glowing beard + crown spikes.
            Part(boss, "Cloak", PrimitiveType.Sphere, new Vector3(0f, 1.5f, -0.55f), new Vector3(1.4f, 1.3f, 0.9f), EnsureMaterial("GodSea_Material", new Color(0.16f, 0.42f, 0.56f), new Color(0.05f, 0.25f, 0.4f)));
            Part(boss, "PaulL", PrimitiveType.Sphere, new Vector3(-0.95f, 1.9f, 0f), new Vector3(0.5f, 0.5f, 0.5f), EnsureMaterial("GodSea_Material", new Color(0.16f, 0.42f, 0.56f), new Color(0.05f, 0.25f, 0.4f)));
            Part(boss, "PaulR", PrimitiveType.Sphere, new Vector3(0.95f, 1.9f, 0f), new Vector3(0.5f, 0.5f, 0.5f), EnsureMaterial("GodSea_Material", new Color(0.16f, 0.42f, 0.56f), new Color(0.05f, 0.25f, 0.4f)));
            Part(boss, "Beard", PrimitiveType.Capsule, new Vector3(0f, 2.35f, 0.18f), new Vector3(0.4f, 0.7f, 0.4f), EnsureMaterial("GodSea_Beard", new Color(0.3f, 0.65f, 0.75f), new Color(0.1f, 0.4f, 0.5f)));
            Part(boss, "CrownSpikeL", PrimitiveType.Cube, new Vector3(-0.28f, 3.3f, 0f), new Vector3(0.12f, 0.35f, 0.12f), EnsureMaterial("GodSea_Crown", new Color(0.35f, 0.6f, 0.7f), new Color(0.15f, 0.5f, 0.65f)));
            Part(boss, "CrownSpikeR", PrimitiveType.Cube, new Vector3(0.28f, 3.3f, 0f), new Vector3(0.12f, 0.35f, 0.12f), EnsureMaterial("GodSea_Crown", new Color(0.35f, 0.6f, 0.7f), new Color(0.15f, 0.5f, 0.65f)));
            Part(boss, "CrownSpikeM", PrimitiveType.Cube, new Vector3(0f, 3.35f, 0f), new Vector3(0.1f, 0.4f, 0.1f), EnsureMaterial("GodSea_Crown", new Color(0.35f, 0.6f, 0.7f), new Color(0.15f, 0.5f, 0.65f)));

            // Trident prongs bolted onto the glaive pivot.
            Part(weaponPivot.gameObject, "ProngL", PrimitiveType.Cube, new Vector3(2.5f, 0.3f, -0.12f), new Vector3(0.06f, 0.55f, 0.06f), EnsureMaterial("Glaive_Material", new Color(0.55f, 0.65f, 0.72f)));
            Part(weaponPivot.gameObject, "ProngR", PrimitiveType.Cube, new Vector3(2.5f, 0.3f, 0.12f), new Vector3(0.06f, 0.55f, 0.06f), EnsureMaterial("Glaive_Material", new Color(0.55f, 0.65f, 0.72f)));
            Part(weaponPivot.gameObject, "ProngM", PrimitiveType.Cube, new Vector3(2.5f, 0.3f, 0f), new Vector3(0.07f, 0.7f, 0.07f), EnsureMaterial("Glaive_Material", new Color(0.55f, 0.65f, 0.72f)));

            gb.weaponPivot = weaponPivot.transform;
            boss.transform.position = offset + new Vector3(3f, 0f, 13f);
        }

        // ---------------------------------------------------------------- sea / world change

        private static void BuildSeaAndWorldChange()
        {
            Material waterMat = EnsureMaterial("SeaWater", new Color(0.06f, 0.28f, 0.4f), new Color(0.05f, 0.3f, 0.45f));

            waterMat.SetFloat("_Mode", 3f);
            waterMat.SetOverrideTag("RenderType", "Transparent");
            waterMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            waterMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            waterMat.SetInt("_ZWrite", 0);
            waterMat.DisableKeyword("_ALPHATEST_ON");
            waterMat.EnableKeyword("_ALPHABLEND_ON");
            waterMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            waterMat.renderQueue = 3000;
            Color waterColor = waterMat.color;
            waterColor.a = 0.55f;
            waterMat.color = waterColor;
            EditorUtility.SetDirty(waterMat);

            // The open ocean fills the southern coast and holds the world change;
            // a low flood reads as a rising tide when the sea god falls. The master
            // Sea object owns its height (WorldChange), while a child visual is
            // gently animated so the water actually moves.
            GameObject sea = new GameObject("Sea");
            GameObject seaVisual = Part(sea, "SeaVisual", PrimitiveType.Cube, Vector3.zero, new Vector3(300f, 0.06f, 260f), waterMat);
            sea.transform.position = new Vector3(0f, -3f, -140f);
            seaVisual.AddComponent<AnimatedWater>();

            // Wet sand between the foam line and the dunes: darker, damp shore.
            Material wetSand = EnsureMaterial("WetSand", new Color(0.36f, 0.33f, 0.25f));
            Box("WetSand", new Vector3(140f, 0.06f, 8f), new Vector3(0f, 0.04f, -24f), wetSand);

            // Visible shallow tide along the shore line: ankle-deep translucent water
            // that runs from the town harbour down to the Drowned Shore bonfire.
            GameObject tide = Box("TidePool", new Vector3(140f, 0.12f, 46f), new Vector3(0f, 0.03f, -37.5f), waterMat);
            tide.AddComponent<AnimatedWater>();
            Material foamMat = EnsureMaterial("SeaFoam", new Color(0.7f, 0.85f, 0.9f, 0.35f));
            foamMat.SetFloat("_Mode", 3f);
            foamMat.SetOverrideTag("RenderType", "Transparent");
            foamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            foamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            foamMat.SetInt("_ZWrite", 0);
            foamMat.EnableKeyword("_ALPHABLEND_ON");
            foamMat.renderQueue = 3000;
            Box("TideFoam", new Vector3(140f, 0.04f, 0.7f), new Vector3(0f, 0.05f, -17.9f), foamMat);

            GameObject wc = new GameObject("WorldChange");
            WorldChange world = wc.AddComponent<WorldChange>();
            world.waterPlane = sea.transform;
            world.dryY = -3f;
            world.floodedY = 0.25f;
            world.dryFog = new Color(0.02f, 0.02f, 0.05f);
            world.dryFogDensity = 0.008f;
            world.floodedFog = new Color(0.02f, 0.2f, 0.25f);
            world.floodedFogDensity = 0.02f;
        }

        // ---------------------------------------------------------------- bonfire

        private static void BuildBonfire(Vector3 pos, string id, string displayName)
        {
            GameObject bonfire = new GameObject("Bonfire");

            GameObject baseCyl = new GameObject("Base");
            baseCyl.transform.SetParent(bonfire.transform, false);
            AddMesh(baseCyl, PrimitiveType.Cylinder, EnsureMaterial("Bonfire_Base", new Color(0.15f, 0.15f, 0.18f)), new Vector3(1.4f, 0.4f, 1.4f));

            GameObject flame = new GameObject("Flame");
            flame.transform.SetParent(bonfire.transform, false);
            flame.transform.localPosition = Vector3.up * 0.7f;
            AddMesh(flame, PrimitiveType.Cube, EnsureMaterial("Flame_Main", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f)), new Vector3(0.6f, 1.2f, 0.6f));

            GameObject glow = new GameObject("GlowLight");
            glow.transform.SetParent(bonfire.transform, false);
            glow.transform.localPosition = Vector3.up * 0.9f;
            Light l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 11f;
            l.intensity = 3f;
            l.color = new Color(1f, 0.5f, 0.15f);

            SphereCollider trigger = bonfire.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.5f;

            Bonfire comp = bonfire.AddComponent<Bonfire>();
            comp.id = id;
            comp.displayName = displayName;
            bonfire.transform.position = pos;
        }

        // ---------------------------------------------------------------- camera

        private static void BuildCamera()
        {
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";

            Camera cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            camGO.AddComponent<AudioListener>();

            ThirdPersonCamera third = camGO.AddComponent<ThirdPersonCamera>();
            third.Init(player.transform, lockOn);
            camGO.AddComponent<ScreenShake>();

            camGO.transform.position = new Vector3(0f, 7f, -2f);
        }

        // ---------------------------------------------------------------- game manager + streaming

        private static void BuildGameManager()
        {
            GameObject gm = new GameObject("GameManager");
            GameManager manager = gm.AddComponent<GameManager>();
            manager.playerController = playerController;
            manager.playerHealth = playerHealth;
            manager.playerStamina = player.GetComponent<PlayerStamina>();
            manager.wallet = player.GetComponent<SoulWallet>();
            manager.progression = player.GetComponent<PlayerProgression>();

            GameObject streamingGO = new GameObject("WorldStreaming");
            manager.streaming = streamingGO.AddComponent<WorldStreaming>();

            gm.AddComponent<SettingsManager>();
        }
    }
}