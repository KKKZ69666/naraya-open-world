using Naraya.AI;
using Naraya.Audio;
using Naraya.Missions;
using Naraya.Player;
using Naraya.SaveSystem;
using Naraya.UI;
using Naraya.Vehicles;
using UnityEngine;

namespace Naraya.World
{
    /// <summary>
    /// Single entry point that initializes every gameplay system, builds the city of NARAYA,
    /// spawns the protagonist, vehicles, NPCs, audio, missions, and responsive Android UI.
    /// Guarantees immediate playability from an empty scene or on Android APK launch.
    /// </summary>
    public class GameBootstrapper : MonoBehaviour
    {
        public static GameBootstrapper Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Core singleton managers
            CreateManager<SaveManager>("SaveManager");
            CreateManager<GraphicsSettingsManager>("GraphicsSettingsManager");
            CreateManager<InteractionSystem>("InteractionSystem");
            CreateManager<EconomyAndInventory>("EconomyAndInventory");
            CreateManager<MapMarkerManager>("MapMarkerManager");
            CreateManager<TimeAndWeatherSystem>("TimeAndWeatherSystem");
            CreateManager<ProceduralAudioManager>("ProceduralAudioManager");
            CreateManager<OutfitCustomizationManager>("OutfitCustomizationManager");
            CreateManager<VehicleManager>("VehicleManager");
            CreateManager<NpcManager>("NpcManager");
            CreateManager<DialogueManager>("DialogueManager");
            CreateManager<ShopManager>("ShopManager");
            CreateManager<MissionManager>("MissionManager");
            CreateManager<NarayaCityBuilder>("NarayaCityBuilder");

            // Directional Sun Light
            Light sun = CreateSunLight();

            // Build 5-district city
            NarayaCityBuilder.Instance.BuildCity();
            TimeAndWeatherSystem.Instance.Initialize(sun, NarayaCityBuilder.Instance.StreetLights);

            // Spawn Main Camera
            GameObject camGo = new GameObject("MainCamera");
            ThirdPersonCamera tpc = camGo.AddComponent<ThirdPersonCamera>();

            // Spawn Protagonist in Downtown plaza facing north
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.1f, -18f);
            PlayerController player = playerGo.AddComponent<PlayerController>();
            player.Initialize(camGo.transform);
            tpc.Target = player.transform;

            // Spawn usable vehicles + ambient traffic
            VehicleManager.Instance.SpawnInitialVehicles();

            // Spawn functioning NPCs across all districts
            NpcManager.Instance.SpawnCityNpcs();

            // Hook Save/Load serialization
            WireSaveCallbacks();

            // Apply saved progress if available, otherwise start fresh
            if (SaveManager.Instance.HasSaveFile())
            {
                SaveManager.Instance.LoadGame();
            }
            else
            {
                GraphicsSettingsManager.Instance.ApplyPreset(Settings.GraphicsQualityPreset.Medium);
                MissionManager.Instance.StartInitialMission();
            }

            // Build complete Android touch UI
            CreateManager<MobileUIBuilder>("MobileUIBuilder").BuildUI();
        }

        private void WireSaveCallbacks()
        {
            SaveManager.Instance.OnBeforeSave += data =>
            {
                PlayerController.Instance?.WriteToSave(data);
                EconomyAndInventory.Instance?.WriteToSave(data);
                OutfitCustomizationManager.Instance?.WriteToSave(data);
                MissionManager.Instance?.WriteToSave(data);
                if (TimeAndWeatherSystem.Instance != null)
                {
                    data.TimeOfDayHours = TimeAndWeatherSystem.Instance.TimeOfDayHours;
                    data.DayNumber = TimeAndWeatherSystem.Instance.DayNumber;
                    data.WeatherType = (int)TimeAndWeatherSystem.Instance.CurrentWeather;
                }
                if (GraphicsSettingsManager.Instance != null)
                {
                    data.Settings = GraphicsSettingsManager.Instance.Settings;
                }
            };

            SaveManager.Instance.OnAfterLoad += data =>
            {
                PlayerController.Instance?.ReadFromSave(data);
                EconomyAndInventory.Instance?.ReadFromSave(data);
                OutfitCustomizationManager.Instance?.ReadFromSave(data);
                MissionManager.Instance?.ReadFromSave(data);
                if (TimeAndWeatherSystem.Instance != null)
                {
                    TimeAndWeatherSystem.Instance.SetTime(data.TimeOfDayHours, data.DayNumber);
                    TimeAndWeatherSystem.Instance.SetWeather((WeatherType)data.WeatherType);
                }
                if (GraphicsSettingsManager.Instance != null && data.Settings != null)
                {
                    GraphicsSettingsManager.Instance.ApplySettings(data.Settings);
                }
                if (ProceduralAudioManager.Instance != null && data.Settings != null)
                {
                    ProceduralAudioManager.Instance.ApplyVolumes(
                        data.Settings.MasterVolume, data.Settings.SfxVolume, data.Settings.AmbientVolume);
                }
            };
        }

        private T CreateManager<T>(string name) where T : Component
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private static Light CreateSunLight()
        {
            GameObject go = new GameObject("SunLight");
            Light sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.65f;
            sun.intensity = 1.15f;
            sun.color = new Color(1.0f, 0.94f, 0.82f);
            go.transform.rotation = Quaternion.Euler(46f, 38f, 0f);
            return sun;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }
        }
    }
}
