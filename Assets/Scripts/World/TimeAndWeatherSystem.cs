using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naraya.World
{
    public enum WeatherType
    {
        Clear = 0,
        Overcast = 1,
        TropicalRain = 2
    }

    /// <summary>
    /// Controls day/night cycle, warm sunlight grading, fog atmosphere, streetlights, and tropical weather.
    /// Starts at 14:27 to match Naraya's sunny golden-afternoon visual direction.
    /// </summary>
    public class TimeAndWeatherSystem : MonoBehaviour
    {
        public static TimeAndWeatherSystem Instance { get; private set; }

        [Range(0f, 24f)]
        public float TimeOfDayHours = 14.45f; // 14:27
        public int DayNumber = 1;
        public float DayDurationMinutes = 18f;
        public bool PauseClock = false;

        public WeatherType CurrentWeather { get; private set; } = WeatherType.Clear;
        public bool IsNight => TimeOfDayHours < 6f || TimeOfDayHours >= 18.25f;

        private Light _sunLight;
        private readonly List<Light> _streetLights = new List<Light>();
        private ParticleSystem _rainParticles;
        private float _weatherTimer = 180f;

        public event Action<WeatherType> OnWeatherChanged;
        public event Action<bool> OnNightStateChanged;
        private bool _lastNightState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Initialize(Light sunLight, List<Light> streetLights)
        {
            _sunLight = sunLight;
            _streetLights.Clear();
            if (streetLights != null)
                _streetLights.AddRange(streetLights);

            CreateRainSystem();
            ApplyLighting();
            _lastNightState = IsNight;
            SetStreetLightsActive(_lastNightState);
        }

        public void SetTime(float hours, int dayNumber = -1)
        {
            TimeOfDayHours = Mathf.Repeat(hours, 24f);
            if (dayNumber > 0) DayNumber = dayNumber;
            ApplyLighting();
            CheckNightTransition();
        }

        public void SetWeather(WeatherType weather)
        {
            if (CurrentWeather == weather) return;
            CurrentWeather = weather;
            if (_rainParticles != null)
            {
                if (weather == WeatherType.TropicalRain) _rainParticles.Play();
                else _rainParticles.Stop();
            }
            ApplyLighting();
            OnWeatherChanged?.Invoke(weather);
        }

        public string GetFormattedTime()
        {
            int h = Mathf.FloorToInt(TimeOfDayHours) % 24;
            int m = Mathf.FloorToInt((TimeOfDayHours - Mathf.Floor(TimeOfDayHours)) * 60f);
            return $"{h:00}:{m:00}";
        }

        private void Update()
        {
            if (!PauseClock && DayDurationMinutes > 0.1f)
            {
                float hoursPerSecond = 24f / (DayDurationMinutes * 60f);
                TimeOfDayHours += Time.deltaTime * hoursPerSecond;
                if (TimeOfDayHours >= 24f)
                {
                    TimeOfDayHours -= 24f;
                    DayNumber++;
                }
            }

            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer <= 0f)
            {
                _weatherTimer = UnityEngine.Random.Range(140f, 260f);
                int roll = UnityEngine.Random.Range(0, 10);
                if (roll < 6) SetWeather(WeatherType.Clear);
                else if (roll < 8) SetWeather(WeatherType.Overcast);
                else SetWeather(WeatherType.TropicalRain);
            }

            if (_rainParticles != null && Camera.main != null && CurrentWeather == WeatherType.TropicalRain)
            {
                Vector3 camPos = Camera.main.transform.position;
                _rainParticles.transform.position = new Vector3(camPos.x, camPos.y + 14f, camPos.z);
            }

            ApplyLighting();
            CheckNightTransition();
        }

        private void CheckNightTransition()
        {
            bool night = IsNight;
            if (night != _lastNightState)
            {
                _lastNightState = night;
                SetStreetLightsActive(night);
                OnNightStateChanged?.Invoke(night);
            }
        }

        private void SetStreetLightsActive(bool active)
        {
            for (int i = 0; i < _streetLights.Count; i++)
            {
                if (_streetLights[i] != null)
                    _streetLights[i].enabled = active;
            }
        }

        private void ApplyLighting()
        {
            // Sun angle: sunrise 6:00 (0 deg), noon 12:00 (90 deg), sunset 18:00 (180 deg)
            float sunPitch = ((TimeOfDayHours - 6f) / 12f) * 180f;
            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(sunPitch, 38f, 0f);
            }

            float dayFactor = Mathf.Clamp01(Mathf.Sin(((TimeOfDayHours - 5.5f) / 13f) * Mathf.PI));
            float goldenFactor = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(TimeOfDayHours - 12f) - 5.2f) / 1.8f);
            if (TimeOfDayHours < 5f || TimeOfDayHours > 19f) dayFactor = 0f;

            float weatherDim = CurrentWeather == WeatherType.Clear ? 1f : (CurrentWeather == WeatherType.Overcast ? 0.72f : 0.55f);

            Color daySky = new Color(0.56f, 0.72f, 0.88f);
            Color goldenSky = new Color(0.91f, 0.65f, 0.44f);
            Color nightSky = new Color(0.08f, 0.11f, 0.18f);

            Color sky = Color.Lerp(nightSky, daySky, dayFactor);
            sky = Color.Lerp(sky, goldenSky, goldenFactor * 0.55f * (CurrentWeather == WeatherType.Clear ? 1f : 0.4f));
            sky *= weatherDim;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(sky, new Color(0.76f, 0.74f, 0.68f), 0.25f * dayFactor);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.16f, 0.19f, 0.26f), new Color(0.55f, 0.53f, 0.48f), dayFactor) * weatherDim;

            if (Camera.main != null)
            {
                Camera.main.backgroundColor = sky;
            }

            if (_sunLight != null)
            {
                Color sunDay = new Color(1.0f, 0.94f, 0.82f);
                Color sunGolden = new Color(1.0f, 0.68f, 0.36f);
                Color moon = new Color(0.42f, 0.52f, 0.75f);
                Color sunColor = Color.Lerp(moon, Color.Lerp(sunDay, sunGolden, goldenFactor * 0.7f), dayFactor);
                _sunLight.color = sunColor;
                _sunLight.intensity = Mathf.Lerp(0.28f, 1.15f, dayFactor) * weatherDim;
            }
        }

        private void CreateRainSystem()
        {
            GameObject go = new GameObject("TropicalRainParticles");
            go.transform.SetParent(transform, false);
            _rainParticles = go.AddComponent<ParticleSystem>();

            var main = _rainParticles.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 24f;
            main.startSize = 0.06f;
            main.maxParticles = 450;
            main.startColor = new Color(0.78f, 0.86f, 0.95f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _rainParticles.emission;
            emission.rateOverTime = 260f;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 1f, 36f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6f;
            renderer.material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));

            go.transform.rotation = Quaternion.Euler(96f, 0f, 0f);
            _rainParticles.Stop();
        }
    }
}
