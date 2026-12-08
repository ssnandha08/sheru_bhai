using System.Collections.Generic;
using Sheru.Core;
using UnityEngine;

namespace Sheru.Audio
{
    /// <summary>
    /// Audio hub (section 13): 4 volume buses wired to Settings, pooled AudioSources,
    /// spatial engine sounds, and a PROCEDURAL PLACEHOLDER SFX synthesizer — zero audio
    /// asset files, fully working sound; real recordings replace synth calls 1:1 later.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour, IGameService
    {
        public static AudioManager Instance { get; private set; }

        public enum Bus { Music, Sfx, Voice, Vehicle }

        private readonly AudioSource[] _pool = new AudioSource[12];
        private readonly Queue<AudioSource> _free = new Queue<AudioSource>(12);
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>(64);
        private readonly Dictionary<Bus, float> _busVolumes = new Dictionary<Bus, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[AudioManager]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
            ((IGameService)Instance).Initialize();
        }

        public void Initialize()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _pool[i] = src;
                _free.Enqueue(src);
            }
            ApplyVolumes();
            EventBus.Subscribe<SettingsChangedEvent>(OnSettings);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<SettingsChangedEvent>(OnSettings);
            if (Instance == this) Instance = null;
        }

        private void OnSettings(SettingsChangedEvent e) => ApplyVolumes();

        private void ApplyVolumes()
        {
            if (!ServiceLocator.TryGet<ISettingsService>(out var s)) return;
            _busVolumes[Bus.Music] = s.Data.volumeMusic;
            _busVolumes[Bus.Sfx] = s.Data.volumeSfx;
            _busVolumes[Bus.Voice] = s.Data.volumeVoice;
            _busVolumes[Bus.Vehicle] = s.Data.volumeVehicle;
        }

        private float Vol(Bus b) => _busVolumes.TryGetValue(b, out var v) ? v : 1f;

        // ------------------------------------------------------------ playback

        /// <summary>Plays a synthesized or cached SFX at a world position (2D if null).</summary>
        public void PlaySfx(string id, Vector3? worldPos = null, float pitchJitter = 0.08f, float volume = 1f)
        {
            var clip = GetClip(id);
            if (clip == null) return;
            if (_free.Count == 0) return; // hard cap: no allocations, drop extras (section 15)

            var src = _free.Dequeue();
            src.clip = clip;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.volume = Mathf.Clamp01(volume * Vol(Bus.Sfx));
            src.loop = false;
            if (worldPos.HasValue)
            {
                src.transform.position = worldPos.Value;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.maxDistance = 60f;
            }
            else src.spatialBlend = 0f;

            src.Play();
            StartCoroutine(ReturnWhenDone(src));
        }

        private System.Collections.IEnumerator ReturnWhenDone(AudioSource src)
        {
            while (src != null && src.isPlaying) yield return null;
            if (src != null) _free.Enqueue(src);
        }

        public AudioSource GetPooledSource()
        {
            if (_free.Count == 0) return null;
            var src = _free.Dequeue();
            src.spatialBlend = 1f;
            return src;
        }

        public void ReturnSource(AudioSource src)
        {
            if (src == null) return;
            src.Stop();
            src.clip = null;
            if (!_free.Contains(src)) _free.Enqueue(src);
        }

        // ------------------------------------------------------------ procedural synth (placeholder, section 13)

        private AudioClip GetClip(string id)
        {
            if (_clipCache.TryGetValue(id, out var c)) return c;
            c = Synthesize(id);
            if (c != null) _clipCache[id] = c;
            return c;
        }

        private static readonly Dictionary<string, (float freq, float dur, int wave, float vol)> SfxTable = new()
        {
            ["click"]     = (880f, 0.05f, 0, 0.5f),
            ["coin"]      = (1320f, 0.18f, 0, 0.7f),
            ["pickup"]    = (660f, 0.12f, 1, 0.6f),
            ["whoosh"]    = (220f, 0.25f, 2, 0.5f),
            ["punch"]     = (140f, 0.12f, 2, 0.9f),
            ["explosion"] = (70f, 0.6f, 2, 1.0f),
            ["roar"]      = (90f, 0.9f, 3, 1.0f),
            ["crash"]     = (110f, 0.35f, 2, 0.9f),
            ["splash"]    = (500f, 0.3f, 2, 0.6f),
            ["siren"]     = (740f, 0.5f, 1, 0.7f),
            ["horn"]      = (440f, 0.35f, 1, 0.8f),
            ["levelup"]   = (990f, 0.5f, 0, 0.8f),
        };

        private AudioClip Synthesize(string id)
        {
            if (!SfxTable.TryGetValue(id, out var p)) return null;

            int sampleRate = 22050;
            int samples = Mathf.CeilToInt(p.dur * sampleRate);
            var data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((p.dur - t) / (p.dur * 0.6f));
                float freq = p.freq;

                // Per-wave character.
                switch (p.wave)
                {
                    case 0: // sine beep
                        phase += freq * 2f * Mathf.PI / sampleRate;
                        data[i] = Mathf.Sin(phase) * env * p.vol;
                        break;
                    case 1: // square-ish (radio/horn)
                        phase += freq * 2f * Mathf.PI / sampleRate;
                        data[i] = (Mathf.Sin(phase) > 0f ? 1f : -1f) * env * p.vol * 0.6f;
                        break;
                    case 2: // noise burst (crash/punch/whoosh)
                        data[i] = (Random.value * 2f - 1f) * env * p.vol *
                                  Mathf.Lerp(1f, 0.2f, t / p.dur);
                        break;
                    case 3: // roar: falling saw + noise
                        phase += (freq * (1f - t / p.dur) + 40f) * 2f * Mathf.PI / sampleRate;
                        data[i] = (Mathf.Sin(phase) * 0.7f + (Random.value * 2f - 1f) * 0.3f) * env * p.vol;
                        break;
                }
            }

            var clip = AudioClip.Create($"synth_{id}", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Synthesized engine tone — pitch tracks speed (section 13 spatial engine audio).</summary>
        public static AudioClip BuildEngineLoop()
        {
            int sampleRate = 22050;
            int seconds = 2;
            var data = new float[sampleRate * seconds];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / sampleRate;
                // Layered low buzz that a pitch-shifted source can rev through.
                data[i] = (Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.5f +
                           Mathf.Sin(t * 2f * Mathf.PI * 110f) * 0.3f +
                           Mathf.Sin(t * 2f * Mathf.PI * 165f) * 0.2f) * 0.35f;
            }
            var clip = AudioClip.Create("engine_loop", data.Length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
