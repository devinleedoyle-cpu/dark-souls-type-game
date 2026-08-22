using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Souls.EditorTools
{
    /// <summary>
    /// Builds the two streamable zone scenes and registers every scene in Build Settings.
    /// The coast zone is the fully-populated Sea God region: grotto, wreck, hounds,
    /// tide callers, lookouts and two bonfires. Ashen Peak stays a placeholder but is
    /// now reachable (steps onto the plateau) and decorated with lava + dead woods.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        // ---------------------------------------------------------------- coast zone

        private static void BuildCoastSouthScene()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            DestroyDefaultRoots(scene);

            Material sandMat = EnsureMaterial("Shore_Sand", new Color(0.55f, 0.50f, 0.37f));
            Material rockMat = EnsureMaterial("Coast_Rock", new Color(0.35f, 0.33f, 0.3f));
            Material flameMat = EnsureMaterial("Flame", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f));
            Material gemMat = EnsureMaterial("Cave_Gem", new Color(0.3f, 0.8f, 1f), new Color(0.25f, 0.75f, 1f));

            // Sandy tint floating over the persistent world ground (visual only).
            Box("CoastGround", new Vector3(92f, 0.06f, 60f), new Vector3(0f, 0.03f, -30f), sandMat);

            // Wreckage props - solid, so they make cover.
            Box("Rock_A", new Vector3(2.2f, 1.6f, 2.2f), new Vector3(-20f, 0.8f, -8f), rockMat, null, true);
            Box("Rock_B", new Vector3(1.6f, 1.2f, 1.6f), new Vector3(-17f, 0.6f, -6f), rockMat, null, true);
            Box("Rock_C", new Vector3(2.8f, 1.4f, 2.8f), new Vector3(22f, 0.7f, -35f), rockMat, null, true);
            Box("Rock_D", new Vector3(1.4f, 1.0f, 1.4f), new Vector3(12f, 0.5f, -46f), rockMat, null, true);
            Box("Rock_E", new Vector3(2f, 2.2f, 2f), new Vector3(-7f, 1.1f, -40f), rockMat, null, true);
            Box("Rock_F", new Vector3(1.8f, 1.3f, 1.8f), new Vector3(34f, 0.65f, -20f), rockMat, null, true);
            Box("Rock_G", new Vector3(1.6f, 1.1f, 1.6f), new Vector3(10f, 0.55f, -30f), rockMat, null, true);
            Box("Rock_H", new Vector3(2.2f, 1.7f, 2.2f), new Vector3(-25f, 0.85f, -30f), rockMat, null, true);

            // ---- Tide Hollow grotto: a sea-cave carved from the western shore. ----
            Box("CaveRoof", new Vector3(12f, 3f, 16f), new Vector3(-30f, 4.5f, -43f), rockMat, null, true);
            Box("CaveWallN", new Vector3(12f, 4f, 1.6f), new Vector3(-30f, 2f, -35.5f), rockMat, null, true);
            Box("CaveWallS", new Vector3(12f, 4f, 1.6f), new Vector3(-30f, 2f, -50.5f), rockMat, null, true);
            Box("CaveWallW", new Vector3(1.6f, 4f, 15f), new Vector3(-36.5f, 2f, -43f), rockMat, null, true);
            Box("CaveTooth", new Vector3(3f, 2.4f, 2f), new Vector3(-26f, 1.2f, -47.5f), rockMat, null, true);
            Box("CrystalA", new Vector3(0.3f, 0.6f, 0.3f), new Vector3(-34.5f, 1.2f, -38f), gemMat);
            Box("CrystalB", new Vector3(0.25f, 0.5f, 0.25f), new Vector3(-27f, 0.75f, -48f), gemMat);
            Box("CrystalC", new Vector3(0.35f, 0.7f, 0.35f), new Vector3(-30f, 1.1f, -37f), gemMat);
            GameObject caveLight = new GameObject("CaveGlow");
            caveLight.transform.position = new Vector3(-30f, 3.2f, -43f);
            Light cl = caveLight.AddComponent<Light>();
            cl.type = LightType.Point;
            cl.range = 16f;
            cl.intensity = 1.6f;
            cl.color = new Color(0.3f, 0.8f, 1f);

            // The Tide Hollow bonfire (fast-travel target inside the grotto).
            BuildBonfire(new Vector3(-30f, 0f, -43f), "tide", "Tide Hollow");
            BuildChest(new Vector3(-33f, 0f, -47f), 200, "Open the sunken hoard");

            BuildBrazier(new Vector3(-27f, 0f, -40f), flameMat);
            BuildBrazier(new Vector3(-24f, 0f, -46f), flameMat);
            BuildBrazier(new Vector3(-11f, 0f, -18f), flameMat);

            // ---- Shore dressing: lookout ruin, tide shrine statue, wreck, driftwood ----
            BuildRuinedColumn(new Vector3(24f, 0f, -12f), 3.6f);
            Box("LookoutRubble", new Vector3(2.5f, 0.6f, 2.5f), new Vector3(26f, 0.3f, -10f), rockMat);
            BuildStatue(new Vector3(18f, 0f, -34f), 180f, 0.9f);
            BuildWreckedBoat(new Vector3(-16f, 0f, -26f), 40f);
            BuildChest(new Vector3(-23f, 0f, -22f), 80, "Open the washed-up crate");

            BuildTree(new Vector3(-25f, 0f, -16f), 1.0f);
            BuildTree(new Vector3(-22f, 0f, -25f), 0.85f);
            BuildTree(new Vector3(27f, 0f, -26f), 1.1f);
            BuildTree(new Vector3(30f, 0f, -38f), 0.9f);
            BuildTree(new Vector3(6f, 0f, -48f), 1.05f);

            BuildBrazier(new Vector3(-9f, 0f, -16f), flameMat);
            BuildBrazier(new Vector3(9f, 0f, -34f), flameMat);
            BuildBrazier(new Vector3(0f, 0f, -48f), flameMat);

            // The Drowned Shore bonfire (fast-travel target of the coast zone).
            BuildBonfire(new Vector3(0f, 0f, -30f), "shore", "Drowned Shore");

            // Patrols guarding the shore: knights, archers, hounds and a cultist caller.
            BuildEnemy(new Vector3(6f, 0f, -34f));
            BuildArcher(new Vector3(-12f, 0f, -18f));
            BuildArcher(new Vector3(16f, 0f, -42f));
            BuildSeaHound(new Vector3(8f, 0f, -24f));
            BuildSeaHound(new Vector3(16f, 0f, -44f));
            BuildSeaHound(new Vector3(-19f, 0f, -45f));
            BuildSeaHound(new Vector3(33f, 0f, -32f));
            BuildTideCaller(new Vector3(-9f, 0f, -20f));
            BuildTideCaller(new Vector3(26f, 0f, -28f));

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(CoastScenePath)));
            EditorSceneManager.SaveScene(scene, CoastScenePath);
        }

        // ---------------------------------------------------------------- ashen peak zone (placeholder)

        private static void BuildAshenPeakScene()
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            DestroyDefaultRoots(scene);

            // This whole cell sits at the eastern foothills, up against the volcanic
            // landmark that lives in the persistent overworld scene.
            Vector3 off = AshenZoneOffset;

            Material ashMat   = EnsureMaterial("Ashen_Rock", new Color(0.16f, 0.14f, 0.12f));
            Material obsidian = EnsureMaterial("Obsidian", new Color(0.08f, 0.08f, 0.11f));
            Material emberMat = EnsureMaterial("Ember_Glow", new Color(1f, 0.4f, 0.08f), new Color(1f, 0.35f, 0.05f));
            Material flameMat = EnsureMaterial("Flame", new Color(1f, 0.55f, 0.1f), new Color(1f, 0.4f, 0.05f));

            // Raised volcanic terrace where the real zone will eventually live.
            Box("AshenPlateau", new Vector3(58f, 0.8f, 120f), off + new Vector3(90f, 0.4f, 0f), ashMat, null, true);
            Box("AshDark", new Vector3(42f, 0.02f, 52f), off + new Vector3(88f, 0.83f, 4f), ashMat);

            // Gate pillars announcing the (future) fire god's domain, with a lintel.
            Box("GateL", new Vector3(1.5f, 8f, 1.5f), off + new Vector3(61f, 4f, -8f), obsidian, null, true);
            Box("GateR", new Vector3(1.5f, 8f, 1.5f), off + new Vector3(61f, 4f, 8f), obsidian, null, true);
            Box("GateLintel", new Vector3(7f, 0.8f, 2f), off + new Vector3(61f, 8.6f, 0f), obsidian, null, true);

            // Steps up onto the plateau so the placeholder is fully accessible.
            Box("GateStep1", new Vector3(1.6f, 0.27f, 6f), off + new Vector3(61.8f, 0.135f, 0f), ashMat, null, true);
            Box("GateStep2", new Vector3(1.6f, 0.27f, 6f), off + new Vector3(62.7f, 0.405f, 0f), ashMat, null, true);
            Box("GateStep3", new Vector3(1.6f, 0.27f, 6f), off + new Vector3(63.6f, 0.675f, 0f), ashMat, null, true);

            // Ember pit + lava pools: previews of the fire god's power (walkable visuals).
            Box("EmberPit", new Vector3(4f, 0.5f, 4f), off + new Vector3(68f, 0.8f, 0f), emberMat);
            GameObject pitLight = new GameObject("EmberPit_Light");
            pitLight.transform.position = off + new Vector3(68f, 3.4f, 0f);
            Light l = pitLight.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 22f;
            l.intensity = 2f;
            l.color = new Color(1f, 0.4f, 0.05f);

            Box("LavaPool_A", new Vector3(2.4f, 0.06f, 3f), off + new Vector3(72f, 0.83f, 6f), emberMat);
            Box("LavaPool_B", new Vector3(3f, 0.06f, 2.2f), off + new Vector3(78f, 0.83f, -10f), emberMat);
            Box("LavaPool_C", new Vector3(2f, 0.06f, 2.6f), off + new Vector3(84f, 0.83f, 14f), emberMat);
            GameObject lavaLight = new GameObject("LavaGlow");
            lavaLight.transform.position = off + new Vector3(78f, 3.4f, -10f);
            Light ll = lavaLight.AddComponent<Light>();
            ll.type = LightType.Point;
            ll.range = 18f;
            ll.intensity = 1.7f;
            ll.color = new Color(1f, 0.4f, 0.05f);

            Box("AshRock_A", new Vector3(3f, 2f, 3f), off + new Vector3(76f, 1f, -14f), ashMat, null, true);
            Box("AshRock_B", new Vector3(2.2f, 1.6f, 2.2f), off + new Vector3(82f, 0.8f, 12f), ashMat, null, true);
            Box("AshRock_C", new Vector3(2.6f, 1.8f, 2.6f), off + new Vector3(70f, 0.9f, 20f), ashMat, null, true);
            Box("AshRock_D", new Vector3(1.8f, 1.4f, 1.8f), off + new Vector3(88f, 0.7f, -6f), ashMat, null, true);
            Box("AshRock_E", new Vector3(2f, 1.5f, 2f), off + new Vector3(80f, 0.75f, 22f), ashMat, null, true);
            Box("AshRock_F", new Vector3(1.6f, 1.2f, 1.6f), off + new Vector3(92f, 0.6f, 2f), ashMat, null, true);

            BuildDeadTree(off + new Vector3(68f, 0.8f, 18f));
            BuildDeadTree(off + new Vector3(76f, 0.8f, -18f));
            BuildDeadTree(off + new Vector3(82f, 0.8f, 4f));
            BuildDeadTree(off + new Vector3(86f, 0.8f, -22f));

            BuildChest(off + new Vector3(72f, 0.8f, 2f), 150, "Open the ember cache");

            BuildBrazier(off + new Vector3(66f, 0.8f, -12f), flameMat);
            BuildBrazier(off + new Vector3(70f, 0.8f, 10f), flameMat);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(AshenScenePath)));
            EditorSceneManager.SaveScene(scene, AshenScenePath);
        }

        // ---------------------------------------------------------------- build settings

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),        // persistent overworld (start)
                new EditorBuildSettingsScene(CoastScenePath, true),   // streamable coastal zone
                new EditorBuildSettingsScene(AshenScenePath, true)    // streamable ashen placeholder
            };
        }
    }
}