using System;

namespace Naraya.Settings
{
    public enum GraphicsQualityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    [Serializable]
    public class GameSettingsData
    {
        public GraphicsQualityPreset GraphicsPreset = GraphicsQualityPreset.Medium;
        public float MasterVolume = 0.85f;
        public float SfxVolume = 0.9f;
        public float AmbientVolume = 0.65f;
        public float CameraSensitivity = 1.0f;
        public bool InvertCameraY = false;
        public bool ShowFpsCounter = false;
        public string ProtagonistName = "Raka";
        public int TargetFrameRate = 30;
    }
}
