using System;
using UnityEngine;

namespace Souls
{
    /// <summary>
    /// Persistent player settings (mouse sensitivity for now). Values survive
    /// quitting via PlayerPrefs and are pushed into the camera the moment they change.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        [Serializable]
        public class SettingsData
        {
            public float mouseSensitivity = 1f;
        }

        public static SettingsManager Instance { get; private set; }

        private static readonly string SaveKey = "souls.settings.v1";

        [SerializeField] private SettingsData data = new SettingsData();

        private const float BaseYaw = 3.2f;
        private const float BasePitch = 2.2f;

        public float MouseSensitivity => data.mouseSensitivity;

        private void Awake()
        {
            Instance = this;
            Load();
        }

        private void Start()
        {
            Apply();
        }

        public void SetMouseSensitivity(float value)
        {
            data.mouseSensitivity = Mathf.Clamp(value, 0.2f, 2.5f);
            Save();
            Apply();
        }

        /// <summary>Re-apply current settings to runtime objects (camera speed).</summary>
        public void Apply()
        {
            ThirdPersonCamera cam = Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;
            if (cam != null)
            {
                cam.yawSpeed = BaseYaw * data.mouseSensitivity;
                cam.pitchSpeed = BasePitch * data.mouseSensitivity;
            }
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                data = JsonUtility.FromJson<SettingsData>(json);
            }
            catch (Exception)
            {
                data = new SettingsData();
            }
        }
    }
}