using CockpitRacer.Core;
using CockpitRacer.Gameplay;
using UnityEngine;

namespace CockpitRacer.Audio
{
    /// <summary>
    /// Procedural multi-channel audio synthesizer (Engine RPM loop, Wind/Road loop, Nitro turbo hiss,
    /// Near-miss Doppler whoosh, Checkpoint fanfare, Countdown beeps, Crash crunch, UI click).
    /// Zero external audio files required — 100% royalty-free!
    /// </summary>
    public class ProceduralAudioController : MonoBehaviour
    {
        private PlayerCarController _player;
        private AudioSource _engineSrc;
        private AudioSource _windSrc;
        private AudioSource _nitroSrc;
        private AudioSource _sfxSrc;

        private AudioClip _nearMissClip;
        private AudioClip _checkpointClip;
        private AudioClip _beepClip;
        private AudioClip _goClip;
        private AudioClip _crashClip;
        private AudioClip _clickClip;

        public void Initialize(PlayerCarController player)
        {
            _player = player;
            AudioListener.volume = SaveService.Data.masterVolume;

            _engineSrc = CreateLoopSource("EngineAudio", BuildEngineLoopClip(), 0.28f);
            _windSrc = CreateLoopSource("WindAudio", BuildNoiseLoopClip(lowPassAlpha: 0.10f), 0.0f);
            _nitroSrc = CreateLoopSource("NitroAudio", BuildNoiseLoopClip(lowPassAlpha: 0.36f), 0.0f);

            var sfxGo = new GameObject("SfxAudio");
            sfxGo.transform.SetParent(transform, false);
            _sfxSrc = sfxGo.AddComponent<AudioSource>();
            _sfxSrc.playOnAwake = false;
            _sfxSrc.spatialBlend = 0f;

            _nearMissClip = BuildNearMissClip();
            _checkpointClip = BuildChordClip(new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.48f);
            _beepClip = BuildToneClip(660f, 0.14f);
            _goClip = BuildToneClip(987.77f, 0.28f);
            _crashClip = BuildCrashClip();
            _clickClip = BuildToneClip(820f, 0.045f);

            GameEvents.NearMissTriggered += OnNearMiss;
            GameEvents.CheckpointReached += OnCheckpoint;
            GameEvents.Crashed += OnCrashed;
        }

        private void OnDestroy()
        {
            GameEvents.NearMissTriggered -= OnNearMiss;
            GameEvents.CheckpointReached -= OnCheckpoint;
            GameEvents.Crashed -= OnCrashed;
        }

        private void Update()
        {
            if (_player == null || _engineSrc == null) return;

            GameState st = GameManager.State;
            if (st == GameState.Paused || st == GameState.Result)
            {
                _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, 0f, Time.unscaledDeltaTime * 10f);
                _windSrc.volume = Mathf.Lerp(_windSrc.volume, 0f, Time.unscaledDeltaTime * 10f);
                _nitroSrc.volume = Mathf.Lerp(_nitroSrc.volume, 0f, Time.unscaledDeltaTime * 12f);
                return;
            }

            float speedNorm = Mathf.Clamp01(_player.SpeedKmh / 190f);
            float targetPitch = (st == GameState.Menu)
                ? 0.85f
                : Mathf.Lerp(0.76f, 2.08f, _player.Rpm01);
            float targetEngineVol = (st == GameState.Menu) ? 0.12f : Mathf.Lerp(0.20f, 0.36f, _player.Rpm01);

            _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, Time.unscaledDeltaTime * 12f);
            _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, targetEngineVol, Time.unscaledDeltaTime * 8f);

            float targetWindVol = (st == GameState.Playing) ? speedNorm * 0.22f : 0.03f;
            _windSrc.volume = Mathf.Lerp(_windSrc.volume, targetWindVol, Time.unscaledDeltaTime * 6f);
            _windSrc.pitch = Mathf.Lerp(0.75f, 1.35f, speedNorm);

            float targetNitroVol = (_player.NitroActive && st == GameState.Playing) ? 0.32f : 0f;
            _nitroSrc.volume = Mathf.Lerp(_nitroSrc.volume, targetNitroVol, Time.unscaledDeltaTime * 10f);
            _nitroSrc.pitch = 1.25f;
        }

        public void PlayCountdownBeep(bool isGo)
        {
            if (_sfxSrc != null) _sfxSrc.PlayOneShot(isGo ? _goClip : _beepClip, 0.55f);
        }

        public void PlayUiClick()
        {
            if (_sfxSrc != null) _sfxSrc.PlayOneShot(_clickClip, 0.35f);
        }

        private void OnNearMiss(int pts, int combo)
        {
            if (_sfxSrc != null)
            {
                _sfxSrc.pitch = Mathf.Clamp(0.95f + combo * 0.06f, 0.95f, 1.35f);
                _sfxSrc.PlayOneShot(_nearMissClip, 0.62f);
                _sfxSrc.pitch = 1f;
            }
        }

        private void OnCheckpoint(int km, float lastKm, float bonus)
        {
            if (_sfxSrc != null) _sfxSrc.PlayOneShot(_checkpointClip, 0.65f);
        }

        private void OnCrashed()
        {
            if (_sfxSrc != null) _sfxSrc.PlayOneShot(_crashClip, 0.85f);
        }

        private AudioSource CreateLoopSource(string name, AudioClip clip, float initialVol)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            src.Play();
            return src;
        }

        private static AudioClip BuildEngineLoopClip()
        {
            const int sr = 22050;
            // Exact integer cycles of 55 Hz fundamental (22050 / 55 = 400.9 -> use 50 Hz = 441 samples * 25 = 11025 samples)
            const int len = 11025;
            const float f0 = 50f;
            var data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float p1 = (t * f0) % 1f;
                float saw = (p1 * 2f - 1f) * 0.42f;
                float h2 = Mathf.Sin(2f * Mathf.PI * f0 * 2f * t) * 0.34f;
                float h3 = Mathf.Sin(2f * Mathf.PI * f0 * 3f * t) * 0.18f;
                float h4 = Mathf.Sin(2f * Mathf.PI * f0 * 4f * t) * 0.10f;
                float raw = (float)System.Math.Tanh((saw + h2 + h3 + h4) * 1.4f);
                lp += 0.22f * (raw - lp);
                data[i] = lp * 0.7f;
            }
            var clip = AudioClip.Create("ProcEngine", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNoiseLoopClip(float lowPassAlpha)
        {
            const int sr = 22050;
            const int len = 22050;
            var data = new float[len];
            uint seed = 98765u;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                float white = (((seed >> 16) & 0xFFFF) / 32767.5f) - 1f;
                lp += lowPassAlpha * (white - lp);
                // Smooth loop crossfade at boundaries
                float env = 1f;
                if (i < 400) env = i / 400f;
                else if (i > len - 400) env = (len - i) / 400f;
                data[i] = lp * env * 0.65f;
            }
            var clip = AudioClip.Create("ProcWind", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildNearMissClip()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.34f);
            var data = new float[len];
            uint seed = 4242u;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float norm = i / (float)len;
                // Doppler whoosh bell curve + crisp reward chime
                float bell = Mathf.Sin(norm * Mathf.PI);
                seed = seed * 1664525u + 1013904223u;
                float n = (((seed >> 16) & 0xFFFF) / 32767.5f) - 1f;
                lp += (0.14f + 0.25f * (1f - norm)) * (n - lp);
                float chime = Mathf.Sin(2f * Mathf.PI * 1174.6f * t) * Mathf.Exp(-t * 11f) * 0.35f;
                data[i] = Mathf.Clamp(lp * bell * 0.85f + chime, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("ProcNearMiss", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildToneClip(float freq, float duration)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * duration);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * (4f / duration));
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.65f;
            }
            var clip = AudioClip.Create("ProcTone", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildChordClip(float[] notes, float duration)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * duration);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * 0.045f;
                    if (t >= start)
                        s += Mathf.Sin(2f * Mathf.PI * notes[n] * (t - start)) * Mathf.Exp(-(t - start) * 6.5f);
                }
                data[i] = Mathf.Clamp(s * 0.28f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("ProcChord", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildCrashClip()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.75f);
            var data = new float[len];
            uint seed = 7777u;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                seed = seed * 1664525u + 1013904223u;
                float white = (((seed >> 16) & 0xFFFF) / 32767.5f) - 1f;
                lp += 0.28f * (white - lp);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 36f, t) * t) * Mathf.Exp(-t * 9f);
                float crunch = lp * Mathf.Exp(-t * 4.2f);
                data[i] = Mathf.Clamp(thud * 0.7f + crunch * 0.85f, -0.98f, 0.98f);
            }
            var clip = AudioClip.Create("ProcCrash", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

