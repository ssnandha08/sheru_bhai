using Sheru.Core;
using UnityEngine;

namespace Sheru.Audio
{
    /// <summary>
    /// Dynamic soundtrack (section 13): three procedurally-synthesized loop layers —
    /// calm / chase / combat — crossfading on game events. PLACEHOLDER loops generated
    /// in code (no audio files); real tracks drop in as AudioClips 1:1.
    /// </summary>
    public sealed class MusicLayerSystem : MonoBehaviour
    {
        public static MusicLayerSystem Instance { get; private set; }

        private AudioSource _calm, _chase, _combat;
        private float _calmW = 1f, _chaseW, _combatW;
        private float _combatSpikeUntil;
        private bool _muted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[MusicLayers]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MusicLayerSystem>();
        }

        private void Awake()
        {
            _calm = MakeLayer("calm", BuildCalmLoop());
            _chase = MakeLayer("chase", BuildChaseLoop());
            _combat = MakeLayer("combat", BuildCombatLoop());

            EventBus.Subscribe<WantedLevelChangedEvent>(OnWanted);
            EventBus.Subscribe<MeleeHitEvent>(OnHit);
            EventBus.Subscribe<MusicLayerEvent>(OnLayerCommand);
            EventBus.Subscribe<GameStateChangedEvent>(OnState);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<WantedLevelChangedEvent>(OnWanted);
            EventBus.Unsubscribe<MeleeHitEvent>(OnHit);
            EventBus.Unsubscribe<MusicLayerEvent>(OnLayerCommand);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnState);
        }

        private AudioSource MakeLayer(string name, AudioClip clip)
        {
            var go = new GameObject($"Music_{name}");
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            src.spatialBlend = 0f;
            return src;
        }

        private void OnWanted(WantedLevelChangedEvent e)
        {
            if (e.NewStars >= 2) _chaseW = 1f;
            else if (e.NewStars == 0) _chaseW = 0f;
        }

        private void OnHit(MeleeHitEvent e)
        {
            if (!e.TargetIsPlayer) _combatSpikeUntil = Time.time + 6f; // combat layer spike on landing hits
        }

        private void OnLayerCommand(MusicLayerEvent e)
        {
            switch (e.Layer)
            {
                case "calm": _calmW = e.TargetWeight; break;
                case "chase": _chaseW = e.TargetWeight; break;
                case "combat": _combatW = e.TargetWeight; break;
            }
        }

        private void OnState(GameStateChangedEvent e)
        {
            bool play = e.Current == GameState.Playing;
            _muted = !play;
            if (play)
            {
                if (!_calm.isPlaying) { _calm.Play(); _chase.Play(); _combat.Play(); }
            }
        }

        private void Update()
        {
            // Combat layer auto-spikes while timer active, else eases out.
            float combatTarget = Time.time < _combatSpikeUntil ? 1f : 0f;
            float chaseTarget = Mathf.Max(_chaseW, combatTarget * 0.6f);

            const float speed = 1.2f;
            _calmW = Mathf.MoveTowards(_calmW, _muted ? 0f : (chaseTarget > 0.5f ? 0.25f : 1f), speed * Time.deltaTime);
            _chaseW = Mathf.MoveTowards(_chaseW, _muted ? 0f : chaseTarget, speed * Time.deltaTime);
            _combatW = Mathf.MoveTowards(_combatW, _muted ? 0f : combatTarget, speed * Time.deltaTime);

            float master = ServiceLocator.TryGet<ISettingsService>(out var s) ? s.Data.volumeMusic : 1f;
            _calm.volume = _calmW * master * 0.55f;
            _chase.volume = _chaseW * master * 0.5f;
            _combat.volume = _combatW * master * 0.5f;

            if (!_calm.isPlaying && !_muted) { _calm.Play(); _chase.Play(); _combat.Play(); }
        }

        // ------------------------------------------------------------ procedural loops (placeholders)

        private static AudioClip BuildCalmLoop()
        {
            // Slow 4-chord pad: C – G – Am – F (sine, 8 s).
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392f },      // C
                new[] { 196f, 246.94f, 293.66f },      // G
                new[] { 220f, 261.63f, 329.63f },      // Am
                new[] { 174.61f, 220f, 261.63f }       // F
            };
            return BuildLoop("calm", 8f, (t) =>
            {
                int idx = Mathf.Min(3, Mathf.FloorToInt(t / 2f));
                float local = t - idx * 2f;
                float env = Mathf.Clamp01(local / 0.4f) * Mathf.Clamp01((2f - local) / 0.5f);
                float v = 0f;
                foreach (var f in chords[idx]) v += Mathf.Sin(t * 2f * Mathf.PI * f) * 0.33f;
                return v * env * 0.5f;
            });
        }

        private static AudioClip BuildChaseLoop()
        {
            // Driving 8th-note arpeggio + kick (6 s).
            float[] scale = { 220f, 261.63f, 329.63f, 440f, 523.25f, 659.25f };
            return BuildLoop("chase", 6f, (t) =>
            {
                float step = Mathf.FloorToInt(t * 4f); // 8ths at 120bpm-ish
                float freq = scale[(int)(step % scale.Length)];
                float arp = Mathf.Sin(t * 2f * Mathf.PI * freq) * 0.35f;
                float kickPhase = (t * 2f) % 1f;
                float kick = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(120f, 50f, kickPhase)) *
                             Mathf.Clamp01(1f - kickPhase * 3f) * 0.7f;
                return arp + kick;
            });
        }

        private static AudioClip BuildCombatLoop()
        {
            // Aggressive stabs + noise hats (4 s).
            return BuildLoop("combat", 4f, (t) =>
            {
                float stabEnv = Mathf.Clamp01(1f - ((t * 2f) % 1f) * 4f);
                float stab = Mathf.Sin(t * 2f * Mathf.PI * 110f) * stabEnv * 0.6f;
                float hat = (Random.value * 2f - 1f) * Mathf.Clamp01(1f - ((t * 8f) % 1f) * 8f) * 0.25f;
                return stab + hat;
            });
        }

        private static AudioClip BuildLoop(string name, float seconds, System.Func<float, float> synth)
        {
            int sampleRate = 22050;
            int n = Mathf.CeilToInt(seconds * sampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(synth((float)i / sampleRate), -1f, 1f);
            var clip = AudioClip.Create($"music_{name}", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>
    /// In-car radio (section 13): 5 fictional stations with original-style metadata,
    /// procedural per-station jingle loops (placeholders), cycle API for phone/vehicle.
    /// </summary>
    public sealed class RadioSystem : MonoBehaviour
    {
        public static RadioSystem Instance { get; private set; }

        public readonly (string name, string genre, string[] tracks)[] Stations =
        {
            ("Radio Sheru", "Anime Rock", new[] { "Lion Heartbeat", "Chappal Rush", "Shehar Hila" }),
            ("Bazaar Beats", "Desi Lo-fi", new[] { "Chai Time", "Rickshaw Riddim", "Masala Moon" }),
            ("Neon FM", "Synth Pop", new[] { "Billboard Dreams", "Neon Namaste", "Midnight Marquee" }),
            ("Desi Drift", "Drum & Bass", new[] { "Handbrake", "Turbo Tarang", "Nitro Nari" }),
            ("Lion Gold", "Orchestral Hits", new[] { "Royal Roar", "Fortress Fanfare", "Gold Mane" }),
        };

        public int CurrentIndex { get; private set; } = -1; // -1 = off

        private AudioSource _src;
        private int _trackIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[RadioSystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RadioSystem>();
        }

        private void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.loop = true;
            _src.spatialBlend = 0f;
            _src.playOnAwake = false;
            _src.volume = 0f;
        }

        /// <summary>Cycles ON → station 1..5 → OFF. Wire to phone Music tile / vehicle.</summary>
        public void Cycle()
        {
            CurrentIndex++;
            if (CurrentIndex >= Stations.Length) CurrentIndex = -1;

            if (CurrentIndex < 0)
            {
                _src.Stop();
                _src.volume = 0f;
                EventBus.Publish(new RadioStationChangedEvent { StationIndex = -1, StationName = "OFF" });
                return;
            }

            _trackIndex = (_trackIndex + 1) % Stations[CurrentIndex].tracks.Length;
            _src.clip = BuildStationJingle(CurrentIndex);
            _src.Play();
            var s = Stations[CurrentIndex];
            EventBus.Publish(new RadioStationChangedEvent
            { StationIndex = CurrentIndex, StationName = s.name });
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"📻 {s.name} — \"{s.tracks[_trackIndex]}\" ({s.genre})", Duration = 3f });
        }

        private void Update()
        {
            // Radio follows the vehicle bus volume; only audible while in a vehicle-ish state.
            float target = CurrentIndex < 0 ? 0f :
                (ServiceLocator.TryGet<ISettingsService>(out var s) ? s.Data.volumeMusic * 0.7f : 0.7f);
            _src.volume = Mathf.MoveTowards(_src.volume, target, Time.deltaTime * 2f);
        }

        private static readonly float[][] StationScales =
        {
            new[] { 261.63f, 293.66f, 329.63f, 392f, 440f },          // rock-ish
            new[] { 220f, 246.94f, 277.18f, 329.63f, 369.99f },       // raga-flavoured
            new[] { 329.63f, 415.3f, 493.88f, 622.25f },              // synth quartal
            new[] { 55f, 110f, 164.81f, 220f },                       // bass-heavy
            new[] { 196f, 261.63f, 392f, 523.25f },                   // fanfare
        };

        private static AudioClip BuildStationJingle(int station)
        {
            float[] scale = StationScales[Mathf.Clamp(station, 0, StationScales.Length - 1)];
            int sampleRate = 22050;
            float seconds = 4f;
            int n = (int)(seconds * sampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sampleRate;
                float step = Mathf.FloorToInt(t * (station == 3 ? 8f : 4f));
                float f = scale[(int)(step % scale.Length)];
                float v = Mathf.Sin(t * 2f * Mathf.PI * f) * 0.4f +
                          Mathf.Sin(t * 2f * Mathf.PI * f * 2f) * 0.15f;
                float beat = Mathf.Clamp01(1f - ((t * 2f) % 1f) * 5f) * 0.3f;
                data[i] = Mathf.Clamp(v + beat, -1f, 1f) * 0.7f;
            }
            var clip = AudioClip.Create($"radio_{station}", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    /// <summary>Adds to any vehicle: pitch-shifted engine loop tracking speed (section 13).</summary>
    public sealed class EngineSound : MonoBehaviour
    {
        private AudioSource _src;
        private Rigidbody _rb;
        private float _maxSpeed = 40f;

        private void Start()
        {
            if (AudioManager.Instance == null) return;
            _src = AudioManager.Instance.GetPooledSource();
            if (_src == null) return;
            _src.clip = AudioManager.BuildEngineLoop();
            _src.loop = true;
            _src.playOnAwake = false;
            _src.spatialBlend = 1f;
            _src.minDistance = 6f;
            _src.maxDistance = 45f;
            _src.pitch = 0.6f;
            _src.volume = 0.35f;
            _src.Play();

            _rb = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (_src == null) return;
            float speed = _rb != null ? _rb.velocity.magnitude : 0f;
            float t = Mathf.Clamp01(speed / _maxSpeed);

            // Stop when player far away (cheap distance gate).
            var focus = FocusTarget.Current;
            if (focus != null && (focus.position - transform.position).sqrMagnitude > 55f * 55f)
            {
                if (_src.isPlaying) _src.Pause();
                return;
            }
            if (!_src.isPlaying) _src.UnPause();

            _src.pitch = Mathf.Lerp(0.55f, 1.9f, t);
            _src.volume = Mathf.Lerp(0.12f, 0.55f, t) *
                (ServiceLocator.TryGet<ISettingsService>(out var s) ? s.Data.volumeVehicle : 1f);
        }

        private void OnDestroy()
        {
            if (_src != null && AudioManager.Instance != null)
                AudioManager.Instance.ReturnSource(_src);
        }
    }
}
