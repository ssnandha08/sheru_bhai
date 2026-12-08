using System.Collections.Generic;
using Sheru.Combat;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Empire
{
    /// <summary>
    /// Territory capture + empire management (section 10): 12 territories across the
    /// districts, gang-war capture (survive 3 rival waves at the marker), passive perks
    /// (safe house hideout, spawn point, shop flag), fortress upgrades, properties.
    /// </summary>
    public sealed class TerritorySystem : MonoBehaviour, ISaveContributor
    {
        public static TerritorySystem Instance { get; private set; }

        [System.Serializable]
        public class Territory
        {
            public string id;
            public string name;
            public DistrictId district;
            public Vector3 position;
            public bool owned;
            public int upgradeLevel;
            public bool hasHideout;
        }

        public readonly List<Territory> Territories = new List<Territory>(12);

        // Capture state
        private string _capturingId;
        private int _wave;
        private float _nextWaveAt;
        private readonly List<GameObject> _waveUnits = new List<GameObject>(16);
        private float _hideoutProximityTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[TerritorySystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<TerritorySystem>();
        }

        private void Awake()
        {
            Instance = this;
            SaveRegistry.Register(this);
            BuildTerritories();
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void OnDestroy()
        {
            SaveRegistry.Unregister("empire");
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        }

        private void BuildTerritories()
        {
            void Add(string id, string name, DistrictId d, Vector3 pos, bool hideout = false)
            {
                Territories.Add(new Territory { id = id, name = name, district = d, position = pos, hasHideout = hideout });
                CreateMarker(id, name, pos);
            }

            Add("t_neon_center", "Neon Strip Core", DistrictId.NeonStrip, new Vector3(120f, 0f, -80f));
            Add("t_neon_docks_edge", "Casino Corner", DistrictId.NeonStrip, new Vector3(-150f, 0f, 140f));
            Add("t_bazaar_lanes", "Bazaar Lanes", DistrictId.OldBazaar, new Vector3(1400f, 0f, 900f), hideout: true);
            Add("t_bazaar_rooftops", "Rooftop Rooks", DistrictId.OldBazaar, new Vector3(1550f, 0f, 760f));
            Add("t_harbor_yard", "Container Yard", DistrictId.Harbor, new Vector3(1800f, 0f, -400f), hideout: true);
            Add("t_harbor_pier", "Pier 9", DistrictId.Harbor, new Vector3(1950f, 0f, -260f));
            Add("t_sakura_gate", "Sakura Gate", DistrictId.SakuraHeights, new Vector3(-900f, 0f, 1600f));
            Add("t_sakura_villa", "Hilltop Villa", DistrictId.SakuraHeights, new Vector3(-1050f, 0f, 1750f));
            Add("t_desert_strip", "Drag Strip", DistrictId.DesertOutskirts, new Vector3(-1700f, 0f, -900f), hideout: true);
            Add("t_jungle_shrine", "Lion Shrine Path", DistrictId.JungleValley, new Vector3(500f, 0f, -1800f), hideout: true);
            Add("t_airport_apron", "Airport Apron", DistrictId.AirportIsland, new Vector3(1900f, 0f, 1700f));
            Add("t_fortress_gate", "Fortress Gate", DistrictId.SheruFortress, new Vector3(-1900f, 0f, 1900f), hideout: true);
        }

        private readonly Dictionary<string, TMPro.TextMeshPro> _markerLabels = new Dictionary<string, TMPro.TextMeshPro>();

        /// <summary>Golden territory pillar + floating name (section 10 world markers).</summary>
        private void CreateMarker(string id, string name, Vector3 pos)
        {
            var root = new GameObject($"Territory_{id}");
            root.transform.position = pos;

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pillar";
            pillar.transform.SetParent(root.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            pillar.transform.localScale = new Vector3(0.8f, 1.5f, 0.8f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = new Color(1f, 0.84f, 0.2f);
            pillar.GetComponent<Renderer>().sharedMaterial = mat;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            var tmp = labelGo.AddComponent<TMPro.TextMeshPro>();
            tmp.text = name;
            tmp.fontSize = 3f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = Color.white;
            _markerLabels[id] = tmp;
        }

        private void TickMarkerInteraction()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;
            var input = MergedInput.Current;
            if (!input.Interact) return;

            foreach (var t in Territories)
            {
                if (t.owned) continue;
                if ((t.position - focus.position).sqrMagnitude > 4f * 4f) continue;
                BeginCapture(t.id);
                return;
            }
        }

        public Territory Find(string id) => Territories.Find(t => t.id == id);
        public int OwnedCount { get { int n = 0; foreach (var t in Territories) if (t.owned) n++; return n; } }

        // ------------------------------------------------------------ capture (section 10)

        /// <summary>Starts a gang-war mini-mission: 3 waves of rivals at the territory.</summary>
        public bool BeginCapture(string territoryId)
        {
            var t = Find(territoryId);
            if (t == null || t.owned || _capturingId != null) return false;

            _capturingId = territoryId;
            _wave = 0;
            _nextWaveAt = Time.time + 2f;
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"GANG WAR: capture {t.name} — survive 3 waves!", Duration = 4f });
            return true;
        }

        private void Update()
        {
            TickMarkerInteraction();
            TickCapture();
            TickHideout();

            // Billboard territory labels + ownership recolour (cheap: on change only handled here).
            var cam = Camera.main;
            if (cam != null)
            {
                foreach (var t in Territories)
                {
                    if (!_markerLabels.TryGetValue(t.id, out var tmp) || tmp == null) continue;
                    tmp.transform.rotation = Quaternion.LookRotation(tmp.transform.position - cam.transform.position);
                    tmp.text = t.owned ? $"★ {t.name}" : t.name;
                    tmp.color = t.owned ? new Color(0.5f, 1f, 0.5f) : Color.white;
                }
            }
        }

        private void TickCapture()
        {
            if (_capturingId == null) return;
            var t = Find(_capturingId);

            // Cleanup dead units.
            _waveUnits.RemoveAll(u => u == null);

            if (_waveUnits.Count == 0 && Time.time >= _nextWaveAt)
            {
                if (_wave >= 3) { FinishCapture(t); return; }
                _wave++;
                SpawnWave(t, _wave);
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = $"Wave {_wave}/3 incoming!", Duration = 2f });
            }
        }

        private void SpawnWave(Territory t, int wave)
        {
            for (int i = 0; i < wave + 1; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                Vector3 pos = t.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(12f, 20f);
                string arch = wave == 3 && i == 0 ? "brawler" : "grunt";
                var u = EnemyFactory.Spawn(arch, pos + Vector3.up, Quaternion.identity);
                // Rival gang tint (red).
                var body = u.transform.Find("Body");
                if (body != null && body.TryGetComponent<Renderer>(out var r))
                {
                    var mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(mpb);
                    var red = new Color(0.75f, 0.2f, 0.25f);
                    mpb.SetColor("_BaseColor", red);
                    mpb.SetColor("_Color", red);
                    r.SetPropertyBlock(mpb);
                }
                _waveUnits.Add(u);
            }
        }

        private void OnEnemyDied(EnemyDiedEvent e)
        {
            // Wave progress is driven by unit list emptiness — nothing needed here,
            // but kills inside a capture could award bonus XP later (section 18).
        }

        private void FinishCapture(Territory t)
        {
            if (t == null) { _capturingId = null; return; }
            t.owned = true;
            t.upgradeLevel = 1;
            _capturingId = null;
            _waveUnits.Clear();

            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"TERRITORY CAPTURED: {t.name}!", Duration = 4f });
            EventBus.Publish(new LionCoinsChangedEvent { Delta = 25, Balance = CurrentCoins() });
            // Perk: territory = passive income hook (section 10) — coins trickle in Step 18 challenges.
        }

        private static int CurrentCoins() =>
            Player.PlayerProgression.Instance != null ? Player.PlayerProgression.Instance.LionCoins : 0;

        // ------------------------------------------------------------ hideouts (section 9/10)

        private void TickHideout()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;

            Territory near = null;
            foreach (var t in Territories)
                if (t.owned && t.hasHideout && (t.position - focus.position).sqrMagnitude < 8f * 8f)
                { near = t; break; }

            if (near != null)
            {
                _hideoutProximityTimer += Time.deltaTime;
                if (_hideoutProximityTimer > 2f)
                {
                    _hideoutProximityTimer = -60f; // once per minute
                    Wanted.WantedSystem.Instance?.EnterHideout();
                }
            }
            else if (_hideoutProximityTimer > 0f) _hideoutProximityTimer = 0f;

            // Leaving hideout re-enables decay-based chases.
            if (_hideoutProximityTimer < -55f && near == null)
            {
                _hideoutProximityTimer = 0f;
                Wanted.WantedSystem.Instance?.ExitHideout();
            }
        }

        // ------------------------------------------------------------ fortress upgrades (section 10)

        public static readonly string[] FortressUpgradeIds =
        {
            "garage", "hangar", "turrets", "training", "casino", "aquarium"
        };

        private readonly DictionaryStringInt _fortress = new DictionaryStringInt();

        public int GetFortressLevel(string id) => _fortress.Get(id, 0);

        public bool UpgradeFortress(string id)
        {
            int lvl = GetFortressLevel(id);
            if (lvl >= 5) return false;
            _fortress.Set(id, lvl + 1);
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"FORTRESS UPGRADE: {id} → lv {lvl + 1}", Duration = 2.5f });
            return true;
        }

        // ------------------------------------------------------------ save
        string ISaveContributor.Id => "empire_territory";

        public void Write(SaveData data)
        {
            data.territories.Clear();
            foreach (var t in Territories)
                data.territories.Add(new TerritorySaveState
                { territoryId = t.id, owned = t.owned, upgradeLevel = t.upgradeLevel });
            data.fortressLevels = _fortress;
        }

        public void Read(SaveData data)
        {
            foreach (var s in data.territories)
            {
                var t = Find(s.territoryId);
                if (t == null) continue;
                t.owned = s.owned;
                t.upgradeLevel = s.upgradeLevel;
            }
            if (data.fortressLevels != null)
            {
                _fortress.keys.Clear();
                _fortress.values.Clear();
                _fortress.keys.AddRange(data.fortressLevels.keys);
                _fortress.values.AddRange(data.fortressLevels.values);
            }
        }
    }
}
