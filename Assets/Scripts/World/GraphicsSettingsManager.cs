using System;
using Naraya.Settings;
using UnityEngine;

namespace Naraya.World
{
    /// <summary>
    /// Applies Low / Medium / High Android-oriented graphics presets.
    /// Optimized for 6-8 GB RAM mid-range MediaTek and Snapdragon devices.
    /// </summary>
    public class GraphicsSettingsManager : MonoBehaviour
    {
        public static GraphicsSettingsManager Instance { get; private set; }

        public GameSettingsData Settings { get; private set; } = new GameSettingsData();
        public event Action<GraphicsQualityPreset> OnPresetApplied;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ApplySettings(GameSettingsData data)
        {
            if (data == null) return;
            Settings = data;
            ApplyPreset(data.GraphicsPreset);
        }

        public void ApplyPreset(GraphicsQualityPreset preset)
        {
            Settings.GraphicsPreset = preset;

            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.lodBias = 0.65f;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = 30;
                    RenderSettings.fogDensity = 0.0085f;
                    SetCameraFarClip(170f);
                    break;

                case GraphicsQualityPreset.Medium:
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 42f;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = 30;
                    RenderSettings.fogDensity = 0.0062f;
                    SetCameraFarClip(240f);
                    break;

                case GraphicsQualityPreset.High:
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowDistance = 75f;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.lodBias = 1.4f;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = 60;
                    RenderSettings.fogDensity = 0.0048f;
                    SetCameraFarClip(320f);
                    break;
            }

            Settings.TargetFrameRate = Application.targetFrameRate;
            OnPresetApplied?.Invoke(preset);
        }

        private static void SetCameraFarClip(float farClip)
        {
            if (Camera.main != null)
            {
                Camera.main.farClipPlane = farClip;
            }
        }

        public float GetNpcSimulationDistance()
        {
            switch (Settings.GraphicsPreset)
            {
                case GraphicsQualityPreset.Low: return 55f;
                case GraphicsQualityPreset.High: return 110f;
                default: return 80f;
            }
        }
    }
}
