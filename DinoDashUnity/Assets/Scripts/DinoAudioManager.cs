using UnityEngine;

namespace DinoDash
{
    /// <summary>
    /// Procedural PCM audio synthesizer + unified Music/SFX gain layer (craft-game-floors audio floor).
    /// Zero silent builds: synthesizes tribal percussion music, ambient wind bed, and crisp SFX with 5ms envelopes.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class DinoAudioManager : MonoBehaviour
    {
        public static DinoAudioManager Instance { get; private set; }

        public float MusicVolume { get; private set; } = 0.72f;
        public float SfxVolume { get; private set; } = 0.85f;
        public bool IsMuted { get; private set; }
        public bool IsDucked { get; private set; }

        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;

        private AudioClip _clipMusic;
        private AudioClip _clipAmbient;
        private AudioClip _clipJump;
        private AudioClip _clipDoubleJump;
        private AudioClip _clipSlide;
        private AudioClip _clipSlam;
        private AudioClip _clipAmber;
        private AudioClip _clipEgg;
        private AudioClip _clipPowerup;
        private AudioClip _clipCloseCall;
        private AudioClip _clipDash;
        private AudioClip _clipSmash;
        private AudioClip _clipShieldBreak;
        private AudioClip _clipTrip;
        private AudioClip _clipBiome;
        private AudioClip _clipUiClick;
        private AudioClip _clipGameOver;

        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            MusicVolume = DinoSaveSystem.MusicVol;
            SfxVolume = DinoSaveSystem.SfxVol;

            _musicSource = CreateSource("MusicSource", true);
            _ambientSource = CreateSource("AmbientSource", true);
            _sfxSource = CreateSource("SfxSource", false);

            SynthesizeAllClips();
            StartBeds();
            ApplyVolumes();
        }

        private AudioSource CreateSource(string childName, bool loop)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private void StartBeds()
        {
            _musicSource.clip = _clipMusic;
            _musicSource.Play();

            _ambientSource.clip = _clipAmbient;
            _ambientSource.Play();
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            DinoSaveSystem.MusicVol = MusicVolume;
            ApplyVolumes();
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            DinoSaveSystem.SfxVol = SfxVolume;
            ApplyVolumes();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            ApplyVolumes();
        }

        public void SetPausedDuck(bool ducked)
        {
            IsDucked = ducked;
            ApplyVolumes();
        }

        public void SetTensionPitch(float tension01)
        {
            if (_musicSource != null)
                _musicSource.pitch = Mathf.Lerp(1.0f, 1.14f, Mathf.Clamp01(tension01));
        }

        private void ApplyVolumes()
        {
            float muteMult = IsMuted ? 0f : 1f;
            float duckMult = IsDucked ? 0.5f : 1f; // -6 dB when paused
            if (_musicSource != null) _musicSource.volume = MusicVolume * 0.28f * muteMult * duckMult;
            if (_ambientSource != null) _ambientSource.volume = MusicVolume * 0.14f * muteMult * duckMult;
            if (_sfxSource != null) _sfxSource.volume = SfxVolume * 0.85f * muteMult;
        }

        private void PlayOneShot(AudioClip clip, float pitch = 1f, float volScale = 1f)
        {
            if (clip == null || _sfxSource == null || IsMuted || SfxVolume <= 0.001f) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, volScale);
        }

        public void PlayJump(bool isDouble) => PlayOneShot(isDouble ? _clipDoubleJump : _clipJump, Random.Range(0.96f, 1.05f), 0.72f);
        public void PlaySlide() => PlayOneShot(_clipSlide, Random.Range(0.95f, 1.06f), 0.55f);
        public void PlaySlam() => PlayOneShot(_clipSlam, Random.Range(0.92f, 1.05f), 0.88f);
        public void PlayAmber(int combo) => PlayOneShot(_clipAmber, Mathf.Clamp(0.92f + combo * 0.055f, 0.92f, 1.65f), 0.68f);
        public void PlayEgg() => PlayOneShot(_clipEgg, 1.0f, 0.85f);
        public void PlayPowerup() => PlayOneShot(_clipPowerup, 1.0f, 0.82f);
        public void PlayCloseCall() => PlayOneShot(_clipCloseCall, Random.Range(1.0f, 1.12f), 0.72f);
        public void PlayDash() => PlayOneShot(_clipDash, 1.0f, 0.95f);
        public void PlaySmash() => PlayOneShot(_clipSmash, Random.Range(0.88f, 1.1f), 0.9f);
        public void PlayShieldBreak() => PlayOneShot(_clipShieldBreak, 1.0f, 0.85f);
        public void PlayTrip() => PlayOneShot(_clipTrip, 1.0f, 0.8f);
        public void PlayBiome() => PlayOneShot(_clipBiome, 1.0f, 0.85f);
        public void PlayUiClick() => PlayOneShot(_clipUiClick, Random.Range(0.96f, 1.05f), 0.6f);
        public void PlayGameOver() => PlayOneShot(_clipGameOver, 1.0f, 0.88f);

        private void SynthesizeAllClips()
        {
            _clipJump = MakeSweep("Jump", 0.14f, 240f, 540f, 0.55f, 0);
            _clipDoubleJump = MakeSweep("DoubleJump", 0.16f, 400f, 840f, 0.58f, 0);
            _clipSlide = MakeNoiseSweep("Slide", 0.11f, 0.35f, 0.08f);
            _clipSlam = MakeSweep("Slam", 0.22f, 160f, 44f, 0.80f, 1);
            _clipAmber = MakeSweep("Amber", 0.10f, 880f, 1320f, 0.55f, 0);
            _clipEgg = MakeTriad("Egg", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.55f);
            _clipPowerup = MakeTriad("Powerup", new[] { 440f, 554.37f, 659.25f, 880f }, 0.10f, 0.60f);
            _clipCloseCall = MakeSweep("CloseCall", 0.12f, 920f, 1480f, 0.45f, 0);
            _clipDash = MakeRoar("DashRoar", 0.34f);
            _clipSmash = MakeNoiseSweep("Smash", 0.19f, 0.85f, 0.15f);
            _clipShieldBreak = MakeSweep("ShieldBreak", 0.24f, 680f, 160f, 0.65f, 2);
            _clipTrip = MakeSweep("Trip", 0.18f, 210f, 95f, 0.60f, 1);
            _clipBiome = MakeTriad("BiomeFanfare", new[] { 392f, 493.88f, 587.33f, 783.99f }, 0.13f, 0.62f);
            _clipUiClick = MakeNoiseSweep("UiClick", 0.025f, 0.40f, 0.35f);
            _clipGameOver = MakeTriad("GameOver", new[] { 311.13f, 277.18f, 233.08f, 174.61f }, 0.15f, 0.65f);
            _clipAmbient = MakeAmbientBed("AmbientBed", 4.0f);
            _clipMusic = MakeTribalLoop("TribalMusic", 4.0f);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            // 5ms fade in/out to prevent clicks
            int fade = Mathf.Min(samples.Length / 4, (int)(SampleRate * 0.005f));
            for (int i = 0; i < fade; i++)
            {
                float t = (float)i / Mathf.Max(1, fade);
                samples[i] *= t;
                samples[samples.Length - 1 - i] *= t;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip MakeSweep(string name, float duration, float fStart, float fEnd, float amp, int wave)
        {
            int n = Mathf.Max(256, (int)(SampleRate * duration));
            float[] s = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float v = wave == 0 ? Mathf.Sin(phase)
                    : wave == 1 ? Mathf.Sign(Mathf.Sin(phase)) * 0.65f
                    : (2f * ((phase / (2f * Mathf.PI)) % 1f) - 1f) * 0.6f;
                float env = Mathf.Pow(1f - t, 1.4f);
                s[i] = v * env * amp;
            }
            return BuildClip(name, s);
        }

        private static AudioClip MakeTriad(string name, float[] freqs, float noteDur, float amp)
        {
            int noteSamples = (int)(SampleRate * noteDur);
            int total = noteSamples * freqs.Length + (int)(SampleRate * 0.08f);
            float[] s = new float[total];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = (int)(k * noteSamples * 0.85f);
                int len = (int)(noteSamples * 1.35f);
                float f = freqs[k];
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / len;
                    float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.3f);
                    float v = Mathf.Sin(2f * Mathf.PI * f * i / SampleRate) * 0.75f
                            + Mathf.Sin(4f * Mathf.PI * f * i / SampleRate) * 0.25f;
                    s[start + i] = Mathf.Clamp(s[start + i] + v * env * amp, -0.95f, 0.95f);
                }
            }
            return BuildClip(name, s);
        }

        private static AudioClip MakeNoiseSweep(string name, float duration, float amp, float lpAlpha)
        {
            int n = Mathf.Max(256, (int)(SampleRate * duration));
            float[] s = new float[n];
            var rng = new System.Random(name.GetHashCode());
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev + lpAlpha * (raw - prev);
                s[i] = prev * (1f - t) * amp;
            }
            return BuildClip(name, s);
        }

        private static AudioClip MakeRoar(string name, float duration)
        {
            int n = (int)(SampleRate * duration);
            float[] s = new float[n];
            var rng = new System.Random(42);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(175f, 68f, t) + Mathf.Sin(t * 45f) * 14f;
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.14f * (raw - lp);
                float env = Mathf.Sin(Mathf.Min(1f, t * 6f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 0.8f);
                s[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.55f + Mathf.Sign(Mathf.Sin(phase * 0.5f)) * 0.2f + lp * 0.55f) * env * 0.78f, -0.95f, 0.95f);
            }
            return BuildClip(name, s);
        }

        private static AudioClip MakeAmbientBed(string name, float duration)
        {
            int n = (int)(SampleRate * duration);
            float[] s = new float[n];
            var rng = new System.Random(101);
            float brown = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.04f;
                brown = Mathf.Clamp(brown * 0.985f + w, -0.6f, 0.6f);
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t);
                s[i] = brown * swell * 0.5f;
            }
            return BuildClip(name, s);
        }

        private static AudioClip MakeTribalLoop(string name, float duration)
        {
            // Energetic 120 BPM prehistoric percussion + pentatonic bass pulse (8 beats = 4s)
            int n = (int)(SampleRate * duration);
            float[] s = new float[n];
            float beatDur = duration / 16f; // 16 sixteenth-notes
            int[] drumPattern = { 2, 0, 1, 0, 2, 1, 0, 1, 2, 0, 1, 1, 2, 0, 1, 0 };
            float[] bassNotes = { 110f, 110f, 130.81f, 146.83f, 110f, 110f, 164.81f, 146.83f };
            var rng = new System.Random(77);

            for (int step = 0; step < 16; step++)
            {
                int hit = drumPattern[step];
                int start = (int)(step * beatDur * SampleRate);
                int len = (int)(0.16f * SampleRate);
                if (hit > 0)
                {
                    float baseF = hit == 2 ? 98f : 190f;
                    float phase = 0f;
                    for (int i = 0; i < len && start + i < n; i++)
                    {
                        float t = (float)i / len;
                        float f = Mathf.Lerp(baseF * 1.4f, baseF * 0.55f, t);
                        phase += (2f * Mathf.PI * f) / SampleRate;
                        float env = Mathf.Pow(1f - t, 2.2f);
                        float click = (i < 160) ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.18f : 0f;
                        s[start + i] += (Mathf.Sin(phase) * 0.55f + click) * env;
                    }
                }
            }

            // Warm prehistoric bass pulse on eighth notes
            for (int b = 0; b < 8; b++)
            {
                int start = (int)(b * (duration / 8f) * SampleRate);
                int len = (int)((duration / 8f) * 0.85f * SampleRate);
                float f = bassNotes[b];
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = (float)i / len;
                    float env = Mathf.Sin(Mathf.Min(1f, t * 10f) * Mathf.PI * 0.5f) * (1f - t * 0.65f);
                    float v = Mathf.Sin(2f * Mathf.PI * f * i / SampleRate) * 0.30f
                            + Mathf.Sin(4f * Mathf.PI * f * i / SampleRate) * 0.08f;
                    s[start + i] = Mathf.Clamp(s[start + i] + v * env, -0.92f, 0.92f);
                }
            }
            return BuildClip(name, s);
        }
    }
}
