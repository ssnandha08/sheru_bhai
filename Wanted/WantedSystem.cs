using System.Collections.Generic;
using Sheru.Combat;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Wanted
{
    /// <summary>
    /// 5-star Wanted system (section 9): heat-driven stars, escalating police response,
    /// decay, hiding (change vehicle/clothes), free bribes (unlimited money), hideouts,
    /// Peaceful/Chaos mode modifiers (section 9 settings). Arrest = anime "BUSTED"
    /// teleport — never game-over harshness.
    /// </summary>
    public sealed class WantedSystem : MonoBehaviour, ISaveContributor
    {
        public static WantedSystem Instance { get; private set; }

        [SerializeField] private float heat;              // 0..100 → stars = ceil(heat/20)
        [SerializeField] private float graceUntil;        // no decay until this time
        [SerializeField] private float lastCrimeAt = -99f;

        public int Stars => Mathf.Clamp(Mathf.CeilToInt(heat / 20f), 0, 5);
        public bool IsHiding { get; private set; }

        private readonly List<GameObject> _units = new List<GameObject>(32);
        private float _respawnTimer;
        private float _bribeCooldown;
        private float _bustRadiusTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[WantedSystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<WantedSystem>();
        }

        private void Awake()
        {
            SaveRegistry.Register(this);
            EventBus.Subscribe<EnemyDiedEvent>(OnCrime);
            EventBus.Subscribe<VehicleStateChangedEvent>(OnVehicleState);
        }

        private void OnDestroy()
        {
            SaveRegistry.Unregister("wanted");
            EventBus.Unsubscribe<EnemyDiedEvent>(OnCrime);
            EventBus.Unsubscribe<VehicleStateChangedEvent>(OnVehicleState);
        }

        // ------------------------------------------------------------ crime / heat

        private void OnCrime(EnemyDiedEvent e)
        {
            if (!e.ByPlayer) return;
            // Police themselves dying adds extra heat (section 9).
            float amount = e.Archetype.Contains("police") || e.Archetype.Contains("swat") ? 50f : 35f;
            AddHeat(amount);
        }

        public void AddHeat(float amount)
        {
            if (ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.peacefulMode) return; // police off
            amount *= (ServiceLocator.TryGet<ISettingsService>(out var s2) && s2.Data.chaosMode) ? 1.5f : 1f;

            int before = Stars;
            heat = Mathf.Clamp(heat + amount, 0f, 100f);
            lastCrimeAt = Time.time;
            graceUntil = Time.time + 6f;
            if (Stars != before) PublishStars(before);
        }

        private void OnVehicleState(VehicleStateChangedEvent e)
        {
            // Changing vehicles while wanted helps lose heat (section 9 "change car").
            if (!e.Entered && Stars > 0) heat = Mathf.Max(0f, heat - 8f);
        }

        private void Update()
        {
            bool peaceful = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.peacefulMode;
            if (peaceful) { if (heat > 0f) { heat = 0f; DespawnAll(); PublishStars(5); } return; }

            int before = Stars;

            // Decay when lying low (section 9).
            if (heat > 0f && Time.time > graceUntil)
            {
                float rate = IsHiding ? 14f : 4.5f;
                heat = Mathf.Max(0f, heat - rate * Time.deltaTime);
                if (heat <= 0f) DespawnAll();
            }

            // Respawn response units as stars change.
            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                _respawnTimer = 2.5f;
                ReconcileResponse();
            }

            // Arrest check (foot cops proximity).
            CheckArrest();

            if (Stars != before) PublishStars(before);

            // Bribe cooldown tick.
            if (_bribeCooldown > 0f) _bribeCooldown -= Time.deltaTime;
        }

        private void PublishStars(int previous) =>
            EventBus.Publish(new WantedLevelChangedEvent { PreviousStars = previous, NewStars = Stars });

        // ------------------------------------------------------------ response (section 9)

        private void ReconcileResponse()
        {
            _units.RemoveAll(u => u == null);
            int want = Stars switch { 0 => 0, 1 => 2, 2 => 4, 3 => 6, 4 => 9, _ => 13 };

            if (_units.Count < want && Stars > 0) SpawnWave(want - _units.Count);
        }

        private void SpawnWave(int count)
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;

            // Spawn ring 45-70 m away, biased toward roads.
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                Vector3 pos = focus.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(45f, 70f);
                if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out var hit, 20f))
                    pos = hit.point;

                string archetype = Stars switch
                {
                    <= 1 => "police_officer",
                    <= 2 => Random.value < 0.6f ? "police_officer" : "police_officer",
                    3 => Random.value < 0.65f ? "police_officer" : "swat",
                    4 => Random.value < 0.5f ? "swat" : "police_officer",
                    _ => Random.value < 0.4f ? "special_agent" : (Random.value < 0.6f ? "swat" : "police_officer")
                };

                var unit = EnemyFactory.Spawn(archetype, pos + Vector3.up, Quaternion.LookRotation(focus.position - pos));
                // Police blue tint.
                var body = unit.transform.Find("Body");
                if (body != null && body.TryGetComponent<Renderer>(out var r))
                {
                    var mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(mpb);
                    var blue = new Color(0.25f, 0.35f, 0.75f);
                    mpb.SetColor("_BaseColor", blue);
                    mpb.SetColor("_Color", blue);
                    r.SetPropertyBlock(mpb);
                }
                unit.AddComponent<PoliceUnit>();
                _units.Add(unit);
            }

            // Vehicles from 2★.
            if (Stars >= 2 && Random.value < 0.7f)
            {
                var car = Vehicles.VehicleFactory.Create("car_45", pos0(focus), Quaternion.identity);
                var ai = car.gameObject.AddComponent<PoliceCarAI>();
                _units.Add(car.gameObject);
            }
            // Roadblock at 3★.
            if (Stars >= 3 && Random.value < 0.5f) SpawnRoadblock(focus);
            // Helicopter from 4★ (section 9).
            if (Stars >= 4 && _units.FindAll(u => u != null && u.name.Contains("heli")).Count < (Stars >= 5 ? 2 : 1))
            {
                var heli = Vehicles.VehicleFactory.Create("heli_6",
                    focus.position + new Vector3(Random.Range(-30f, 30f), 60f, Random.Range(-30f, 30f)),
                    Quaternion.identity);
                heli.gameObject.AddComponent<PoliceHeliAI>();
                _units.Add(heli.gameObject);
            }
        }

        private static Vector3 pos0(Transform focus) =>
            focus.position + new Vector3(Random.Range(-40f, 40f), 1.5f, Random.Range(-40f, 40f));

        private void SpawnRoadblock(Transform focus)
        {
            Vector3 dir = (focus.forward.sqrMagnitude > 0.1f ? focus.forward : Vector3.forward).normalized;
            Vector3 ahead = focus.position + dir * 60f;
            if (Physics.Raycast(ahead + Vector3.up * 5f, Vector3.down, out var hit, 20f)) ahead = hit.point;

            for (int i = -1; i <= 1; i += 2)
            {
                var car = Vehicles.VehicleFactory.Create("car_45",
                    ahead + new Vector3(dir.z, 0f, -dir.x) * (i * 5f), Quaternion.LookRotation(-dir));
                _units.Add(car.gameObject);
            }
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "⚠ ROADBLOCK AHEAD!", Duration = 3f });
        }

        private void DespawnAll()
        {
            foreach (var u in _units) if (u != null) Destroy(u);
            _units.Clear();
        }

        // ------------------------------------------------------------ arrest / escape (section 9)

        private void CheckArrest()
        {
            var focus = FocusTarget.Current;
            if (focus == null || Stars == 0) { _bustRadiusTimer = 0f; return; }

            // Only when on foot (in a car you can outrun them).
            bool onFoot = focus.GetComponent<CharacterController>() != null ||
                          focus.root.GetComponent<CharacterController>() != null;
            if (!onFoot) { _bustRadiusTimer = 0f; return; }

            float nearest = float.MaxValue;
            foreach (var u in _units)
            {
                if (u == null) continue;
                var p = u.GetComponent<PoliceUnit>();
                if (p == null) continue;
                nearest = Mathf.Min(nearest, Vector3.Distance(u.transform.position, focus.position));
            }

            if (nearest < 2.2f)
            {
                _bustRadiusTimer += Time.deltaTime;
                if (_bustRadiusTimer > 1.6f) Busted();
            }
            else _bustRadiusTimer = Mathf.Max(0f, _bustRadiusTimer - Time.deltaTime);
        }

        private void Busted()
        {
            _bustRadiusTimer = 0f;
            int prev = Stars;
            heat = 0f;
            DespawnAll();
            PublishStars(prev);

            // Teleport to nearest district hub ("police station" stand-in).
            var focus = FocusTarget.Current;
            if (focus != null)
            {
                var pts = World.MapController.Points;
                Vector3 station = pts.Count > 0 ? pts[0].Position : Vector3.zero;
                float best = float.MaxValue;
                foreach (var p in pts)
                {
                    float d = (p.Position - focus.position).sqrMagnitude;
                    if (d < best) { best = d; station = p.Position; }
                }
                focus.root.position = station + Vector3.up * 1.5f;
            }

            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = "BUSTED! ...Sheru talked his way out. (heat cleared)", Duration = 4f });
        }

        /// <summary>Pay a bribe — free with unlimited money (section 9), 30 s cooldown.</summary>
        public void Bribe()
        {
            if (Stars == 0) return;
            if (_bribeCooldown > 0f)
            {
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Bribe already paid recently", Duration = 1.5f });
                return;
            }
            _bribeCooldown = 30f;
            if (ServiceLocator.TryGet<ISaveService>(out var save)) save.RegisterSpending(99999); // fun "spent" stat
            heat = Mathf.Max(0f, heat - 40f);
            if (heat <= 0f) DespawnAll();
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "Bribe paid ∞ — heat reduced!", Duration = 2.5f });
        }

        /// <summary>Hideout (fortress/safehouse) clears all heat (section 9).</summary>
        public void EnterHideout()
        {
            IsHiding = true;
            heat = 0f;
            DespawnAll();
            PublishStars(Stars);
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "HIDEOUT — heat cleared", Duration = 2f });
        }

        public void ExitHideout() => IsHiding = false;

        // ------------------------------------------------------------ save
        string ISaveContributor.Id => "wanted";
        public void Write(SaveData data) => data.wantedLevel = Stars;
        public void Read(SaveData data)
        {
            heat = Mathf.Clamp(data.wantedLevel, 0, 5) * 20f;
            if (heat > 0f) PublishStars(0);
        }
    }
}
