using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Smooth 24-hour cycle for the overworld: a procedural skybox, a sun that
    /// sweeps the sky, a faint moon opposite it, ambient/fog that breathe between
    /// day and night, and a simple star dome that fades in after sunset. The whole
    /// thing lerps continuously - no preset snapping.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class DayNightController : MonoBehaviour
    {
        [Header("Clock")]
        [Tooltip("Real seconds for one full day/night cycle.")]
        public float dayLengthSeconds = 300f;
        [Tooltip("Starting hour of the day (0-24).")]
        public float startHour = 8.5f;

        [Header("Lights")]
        public Light sun;
        public Light moon;

        [Header("Mood")]
        public Color daySky = new Color(0.45f, 0.62f, 0.9f);
        public Color nightSky = new Color(0.02f, 0.03f, 0.1f);
        public Color dayFog = new Color(0.55f, 0.62f, 0.72f);
        public Color nightFog = new Color(0.03f, 0.05f, 0.11f);
        public float dayFogDensity = 0.0055f;
        public float nightFogDensity = 0.008f;
        public Color dayAmbient = new Color(0.72f, 0.74f, 0.78f);
        public Color nightAmbient = new Color(0.06f, 0.08f, 0.16f);

        [Header("Sun & moon")]
        public float sunMaxIntensity = 1.15f;
        public float moonMaxIntensity = 0.28f;
        public Color sunNoon = new Color(1f, 0.94f, 0.82f);
        public Color sunDusk = new Color(1f, 0.45f, 0.2f);

        /// <summary>0 (night) .. 1 (noon) - lets other systems read the time of day.</summary>
        public float SunFactor { get; private set; }

        public float Hour { get; private set; }

        private Material sky;
        private Transform starDome;
        private Material starMat;
        private Texture2D starTexture;
        private bool flooded;
        private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int AtmosphereThickness = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int SunSize = Shader.PropertyToID("_SunSize");
        private static readonly int SunColor = Shader.PropertyToID("_SunColor");

        private void Awake()
        {
            Hour = startHour;

            sky = new Material(Shader.Find("Skybox/Procedural"));
            RenderSettings.skybox = sky;
            if (sun != null) RenderSettings.sun = sun;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;

            // Star dome: a huge inverted transparent sphere with a generated star field.
            starTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int x = 0; x < 128; x++)
            {
                for (int y = 0; y < 128; y++)
                {
                    float v = Random.value;
                    Color c = v > 0.998f ? new Color(1f, 1f, 1f, 1f) : (v > 0.99f ? new Color(0.8f, 0.85f, 1f, 0.8f) : new Color(0f, 0f, 0f, 0f));
                    starTexture.SetPixel(x, y, c);
                }
            }
            starTexture.Apply();
            starTexture.wrapMode = TextureWrapMode.Repeat;

            GameObject dome = new GameObject("StarDome");
            dome.transform.SetParent(transform, false);
            dome.transform.localScale = new Vector3(-800f, 800f, 800f);
            MeshFilter mf = dome.AddComponent<MeshFilter>();
            MeshRenderer mr = dome.AddComponent<MeshRenderer>();
            mf.sharedMesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            starMat = new Material(Shader.Find("Unlit/Transparent"));
            starMat.mainTexture = starTexture;
            starMat.color = new Color(1f, 1f, 1f, 0f);
            mr.sharedMaterial = starMat;
            starDome = dome.transform;

            if (ShardSystem.Instance != null)
                ShardSystem.Instance.OnShardAcquired += OnShardAcquired;
            PlayerProgression p = GameManager.Instance != null ? GameManager.Instance.progression : null;
            flooded = p != null && p.WorldChanged;
        }

        private void OnDestroy()
        {
            if (ShardSystem.Instance != null)
                ShardSystem.Instance.OnShardAcquired -= OnShardAcquired;
        }

        private void OnShardAcquired(string godId)
        {
            if (godId == "sea") flooded = true;
        }

        private void Update()
        {
            Hour = Mathf.Repeat(Hour + Time.deltaTime * (24f / dayLengthSeconds), 24f);

            // Sun height: 0 at dawn/dusk, peaks at noon, negative at night.
            float sunH = Mathf.Sin(Mathf.PI * (Hour - 6f) / 12f);
            SunFactor = Mathf.Clamp01(sunH);

            UpdateSun(sunH);
            UpdateMoon(sunH);
            UpdateSky(sunH);
            UpdateAmbientAndFog(sunH);
        }

        private void UpdateSun(float sunH)
        {
            if (sun == null) return;

            // Sweep the whole sky once per day so sunrise is east and sunset west.
            float azimuth = (Hour / 24f) * 360f;
            float elevation = sunH * 66f;
            sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            float light = Mathf.Clamp01(sunH);
            sun.intensity = Mathf.Lerp(0.02f, sunMaxIntensity, light);
            sun.color = Color.Lerp(Color.Lerp(nightSky, sunDusk, Mathf.Clamp01(sunH + 0.25f)), sunNoon, Mathf.Clamp01(sunH));
            sun.shadows = sunH > 0.03f ? LightShadows.Soft : LightShadows.None;
        }

        private void UpdateMoon(float sunH)
        {
            if (moon == null) return;
            moon.intensity = moonMaxIntensity * Mathf.Clamp01(-sunH);
            moon.color = new Color(0.75f, 0.8f, 0.95f);
            moon.shadows = LightShadows.Soft;
        }

        private void UpdateSky(float sunH)
        {
            if (sky == null) return;

            float day = Mathf.Clamp01(sunH);
            Color skyTint = Color.Lerp(nightSky, daySky, day);
            sky.SetColor(SkyTint, skyTint);
            sky.SetColor(GroundColor, Color.Lerp(new Color(0.04f, 0.04f, 0.06f), new Color(0.35f, 0.32f, 0.28f), day));
            sky.SetColor(SunColor, Color.Lerp(Color.white, sunDusk, Mathf.Clamp01(sunH + 0.15f)));
            sky.SetFloat(Exposure, Mathf.Lerp(0.15f, 1.1f, day));
            sky.SetFloat(AtmosphereThickness, Mathf.Lerp(2.2f, 1.15f, day));
            sky.SetFloat(SunSize, Mathf.Lerp(0.12f, 0.045f, day));

            if (starMat != null)
            {
                float a = Mathf.Clamp01(-sunH) * 0.9f;
                Color sc = starMat.color;
                sc.a = a;
                starMat.color = sc;
                starDome.gameObject.SetActive(a > 0.01f);
            }
        }

        private void UpdateAmbientAndFog(float sunH)
        {
            float day = Mathf.Clamp01(sunH);

            RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, day);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.55f, 1f, day);

            // Fog breathes with the sky; a flooded world keeps a wet, green-tinged base.
            Color targetFog = Color.Lerp(nightFog, dayFog, day);
            if (flooded) targetFog = Color.Lerp(targetFog, new Color(0.05f, 0.18f, 0.22f), 0.35f);

            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFog, 1f - Mathf.Exp(-Time.deltaTime * 2f));
            RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, dayFogDensity, day);
        }
    }
}
