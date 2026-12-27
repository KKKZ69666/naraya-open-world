using UnityEngine;

namespace Naraya.Audio
{
    /// <summary>
    /// Synthesizes original royalty-free audio buffers at runtime so Naraya ships with
    /// complete sound effects (footsteps, engine hum, horn, chimes, ambient breeze, rain)
    /// and zero copyrighted audio dependencies.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        public float MasterVolume = 0.85f;
        public float SfxVolume = 0.9f;
        public float AmbientVolume = 0.65f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private AudioSource _engineSource;

        private AudioClip _footstepClip;
        private AudioClip _hornClip;
        private AudioClip _uiClickClip;
        private AudioClip _cashClip;
        private AudioClip _missionCompleteClip;
        private AudioClip _crashClip;
        private AudioClip _engineClip;
        private AudioClip _ambientClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.playOnAwake = false;

            _engineSource = gameObject.AddComponent<AudioSource>();
            _engineSource.loop = true;
            _engineSource.playOnAwake = false;

            GenerateClips();
            StartAmbient();
        }

        public void ApplyVolumes(float master, float sfx, float ambient)
        {
            MasterVolume = Mathf.Clamp01(master);
            SfxVolume = Mathf.Clamp01(sfx);
            AmbientVolume = Mathf.Clamp01(ambient);
            _ambientSource.volume = MasterVolume * AmbientVolume * 0.25f;
        }

        private void GenerateClips()
        {
            _footstepClip = CreateNoiseBurst("Footstep", 0.08f, 0.35f, 0.2f);
            _crashClip = CreateNoiseBurst("Crash", 0.22f, 0.5f, 0.08f);
            _hornClip = CreateToneClip("Horn", 0.32f, 392f, 494f, 0.3f);
            _uiClickClip = CreateToneClip("UiClick", 0.06f, 680f, 0f, 0.25f);
            _cashClip = CreateChimeClip("Cash", 0.28f, new[] { 880f, 1175f });
            _missionCompleteClip = CreateChimeClip("MissionComplete", 0.75f, new[] { 523f, 659f, 784f, 1046f });
            _engineClip = CreateEngineLoop("EngineLoop", 0.5f);
            _ambientClip = CreateAmbientLoop("CityAmbient", 2.0f);
        }

        private void StartAmbient()
        {
            _ambientSource.clip = _ambientClip;
            _ambientSource.volume = MasterVolume * AmbientVolume * 0.22f;
            _ambientSource.Play();
        }

        public void PlayFootstep(bool running)
        {
            _sfxSource.pitch = Random.Range(0.88f, 1.15f);
            _sfxSource.PlayOneShot(_footstepClip, MasterVolume * SfxVolume * (running ? 0.32f : 0.18f));
        }

        public void PlayHorn()
        {
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_hornClip, MasterVolume * SfxVolume * 0.45f);
        }

        public void PlayUiClick()
        {
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_uiClickClip, MasterVolume * SfxVolume * 0.35f);
        }

        public void PlayCash()
        {
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_cashClip, MasterVolume * SfxVolume * 0.4f);
        }

        public void PlayMissionComplete()
        {
            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(_missionCompleteClip, MasterVolume * SfxVolume * 0.55f);
        }

        public void PlayImpact(float intensity)
        {
            _sfxSource.pitch = Random.Range(0.75f, 1.05f);
            _sfxSource.PlayOneShot(_crashClip, MasterVolume * SfxVolume * Mathf.Clamp01(intensity) * 0.5f);
        }

        public void UpdateEngineSound(bool active, float speedRatio, float basePitch)
        {
            if (!active)
            {
                if (_engineSource.isPlaying) _engineSource.Stop();
                return;
            }

            if (!_engineSource.isPlaying)
            {
                _engineSource.clip = _engineClip;
                _engineSource.Play();
            }

            _engineSource.pitch = Mathf.Lerp(basePitch * 0.72f, basePitch * 1.95f, Mathf.Clamp01(speedRatio));
            _engineSource.volume = MasterVolume * SfxVolume * Mathf.Lerp(0.14f, 0.32f, Mathf.Clamp01(speedRatio));
        }

        private static AudioClip CreateNoiseBurst(string name, float duration, float amp, float lowPass)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float env = 1f - (float)i / samples;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, white, lowPass);
                data[i] = prev * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float duration, float freqA, float freqB, float amp)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.PI * ((float)i / samples));
                float sig = Mathf.Sin(2f * Mathf.PI * freqA * t);
                if (freqB > 0f) sig = (sig + Mathf.Sin(2f * Mathf.PI * freqB * t)) * 0.5f;
                data[i] = sig * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(string name, float duration, float[] notes)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            int perNote = Mathf.Max(1, samples / notes.Length);
            for (int i = 0; i < samples; i++)
            {
                int idx = Mathf.Min(notes.Length - 1, i / perNote);
                float local = (float)(i % perNote) / perNote;
                float env = Mathf.Clamp01(1f - local);
                float t = (float)i / sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[idx] * t) * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateEngineLoop(string name, float duration)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float sig =
                    Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.5f +
                    Mathf.Sin(2f * Mathf.PI * 116f * t) * 0.25f +
                    Mathf.Sin(2f * Mathf.PI * 174f * t) * 0.12f;
                data[i] = sig * 0.35f;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoop(string name, float duration)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(777);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / duration / sr;
                float breeze = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = Mathf.Lerp(prev, white, 0.04f);
                data[i] = prev * breeze * 0.25f;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
