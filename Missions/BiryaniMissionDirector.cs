using Sheru.Combat;
using Sheru.Core;
using Sheru.Data;
using Sheru.Vehicles;
using TMPro;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// First playable mission director — "Mama Rani's Biryani Run" (section 21).
    /// On mission start it builds the Old Bazaar run: rickshaw, 3 customers with
    /// floating markers, destructible market stalls, and a rival gang ambush.
    /// Drives Deliver/EnterVehicle progress into MissionManager and cleans up after.
    /// This is the template for per-mission directors of the other 240+ missions.
    /// </summary>
    public sealed class BiryaniMissionDirector : MonoBehaviour
    {
        public const string MissionId = "mama_biryani_run";

        public static BiryaniMissionDirector Instance { get; private set; }

        private GameObject _sceneRoot;
        private Transform[] _customers;
        private int _currentCustomer;
        private bool _running;
        private float _reportCooldown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[BiryaniDirector]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<BiryaniMissionDirector>();
        }

        private void Awake()
        {
            EventBus.Subscribe<MissionStartedEvent>(OnStarted);
            EventBus.Subscribe<MissionCompletedEvent>(OnEnded);
            EventBus.Subscribe<MissionFailedEvent>(OnEnded);
            EventBus.Subscribe<VehicleStateChangedEvent>(OnVehicleState);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<ObjectiveAdvancedEvent>(OnObjectiveAdvanced);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<MissionStartedEvent>(OnStarted);
            EventBus.Unsubscribe<MissionCompletedEvent>(OnEnded);
            EventBus.Unsubscribe<MissionFailedEvent>(OnEnded);
            EventBus.Unsubscribe<VehicleStateChangedEvent>(OnVehicleState);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<ObjectiveAdvancedEvent>(OnObjectiveAdvanced);
        }

        private void OnObjectiveAdvanced(ObjectiveAdvancedEvent e)
        {
            if (e.MissionId != MissionId || e.MissionCompleted) return;
            _currentCustomer++;
            _reportCooldown = 0f;
            if (_currentCustomer == 1)
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Box delivered! (1/3 customers)", Duration = 2f });
            else if (_currentCustomer == 2)
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Box delivered! (2/3 customers) — rival gang ahead!", Duration = 2.5f });
        }

        // ------------------------------------------------------------ lifecycle

        private void OnStarted(MissionStartedEvent e)
        {
            if (e.MissionId != MissionId) return;
            Cleanup();
            BuildScene();
            _running = true;
            _currentCustomer = 0;
        }

        private void OnEnded(MissionCompletedEvent e)
        {
            if (e.MissionId != MissionId) return;
            _running = false;
            Cleanup(); // poof the set away (anime style)
        }

        private void OnEnded(MissionFailedEvent e)
        {
            if (e.MissionId != MissionId) return;
            _running = false;
            Cleanup();
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            if (!_running) return;
            MissionManager.Instance?.ReportFail("player_down");
        }

        private void OnVehicleState(VehicleStateChangedEvent e)
        {
            if (!_running || !e.Entered) return;
            MissionManager.Instance?.Report(ObjectiveType.EnterVehicle, "any");
        }

        // ------------------------------------------------------------ scene build

        private void BuildScene()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;
            Vector3 origin = focus.position;
            _sceneRoot = new GameObject("BiryaniSet");

            // --- Rickshaw right next to Mama's spot ---
            var rickshaw = Garage.Instance.Summon("chhota_auto", origin, focus.forward);
            // (summon places it ~12 m ahead — good enough for "take the rickshaw")

            // --- Route: three customers snaking through Old Bazaar (section 21) ---
            Vector3[] customerOffsets = { new Vector3(35f, 0f, 18f), new Vector3(75f, 0f, -22f), new Vector3(115f, 0f, 26f) };
            string[] names = { "Customer 1 (Bhola)", "Customer 2 (Pink Salwar Aunty)", "Customer 3 (???)", };
            Color[] colors = { new Color(0.5f, 0.9f, 0.6f), new Color(0.6f, 0.8f, 1f), new Color(1f, 0.7f, 0.4f) };

            _customers = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var c = new GameObject($"Customer_{i}");
                c.transform.SetParent(_sceneRoot.transform, false);
                c.transform.position = origin + customerOffsets[i];

                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.transform.SetParent(c.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = colors[i];
                body.GetComponent<Renderer>().sharedMaterial = mat;

                // Floating marker + label
                var mk = new GameObject("Mk");
                mk.transform.SetParent(c.transform, false);
                mk.transform.localPosition = new Vector3(0f, 2.6f, 0f);
                var tmp = mk.AddComponent<TextMeshPro>();
                tmp.text = i == 2 ? "📦❓" : "📦";
                tmp.fontSize = 5f;
                tmp.alignment = TextAlignmentOptions.Center;

                var lb = new GameObject("Name");
                lb.transform.SetParent(c.transform, false);
                lb.transform.localPosition = new Vector3(0f, 2.15f, 0f);
                var ltmp = lb.AddComponent<TextMeshPro>();
                ltmp.text = names[i];
                ltmp.fontSize = 1.8f;
                ltmp.alignment = TextAlignmentOptions.Center;
                ltmp.color = Color.white;

                _customers[i] = c.transform;
            }

            // --- Destructible market stalls along the route (section 21) ---
            for (int i = 0; i < 8; i++)
            {
                var stall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stall.name = "Stall";
                stall.transform.SetParent(_sceneRoot.transform, false);
                Vector3 side = (i % 2 == 0 ? Vector3.right : Vector3.left) * Random.Range(6f, 11f);
                stall.transform.position = origin + new Vector3(10f + i * 14f, 0.8f, 0f) + side;
                stall.transform.localScale = new Vector3(Random.Range(2.5f, 4f), 1.6f, Random.Range(2f, 3f));
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                m.color = Color.HSVToRGB(Random.value, 0.5f, 0.85f);
                stall.GetComponent<Renderer>().sharedMaterial = m;
                stall.AddComponent<DestructibleProp>();
            }

            // --- Rival gang ambush mid-route (section 21) ---
            Vector3 ambush = origin + customerOffsets[1];
            EnemyFactory.Spawn("grunt", ambush + new Vector3(6f, 1f, 5f), Quaternion.identity);
            EnemyFactory.Spawn("grunt", ambush + new Vector3(-5f, 1f, 7f), Quaternion.identity);
            EnemyFactory.Spawn("brawler", ambush + new Vector3(0f, 1f, 9f), Quaternion.identity);

            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = "Rival gang spotted near Customer 2 — protect the boxes!", Duration = 4f });
        }

        private void Cleanup()
        {
            if (_sceneRoot != null) { Destroy(_sceneRoot); _sceneRoot = null; }
            _customers = null;
        }

        // ------------------------------------------------------------ deliver progress

        private void Update()
        {
            if (!_running || _customers == null || MissionManager.Instance == null) return;

            var mm = MissionManager.Instance;
            var focus = FocusTarget.Current;
            if (focus == null) return;
            if (mm.ActiveMissionId != MissionId) return;

            _reportCooldown -= Time.deltaTime;
            if (_currentCustomer >= _customers.Length) return;

            var c = _customers[_currentCustomer];
            if (c == null) return;

            // Marker pulse (fun anime bounce).
            var mk = c.GetChild(0);
            mk.localPosition = new Vector3(0f, 2.6f + Mathf.Sin(Time.time * 4f) * 0.2f, 0f);

            // Billboard marker.
            var cam = Camera.main;
            if (cam != null)
                mk.rotation = Quaternion.LookRotation(mk.position - cam.transform.position);

            // In range → keep reporting Deliver until MissionManager advances the
            // objective (each customer needs 2/2/1 box reports). Cooldown prevents
            // double-counting the same frame; ObjectiveAdvancedEvent moves us on.
            if ((c.position - focus.position).sqrMagnitude < 3.5f * 3.5f && _reportCooldown <= 0f)
            {
                mm.Report(ObjectiveType.Deliver, "box");
                _reportCooldown = 1.1f;
            }

            // Twist (section 21): the moment the LAST objective completes.
            if (_currentCustomer == 2 && mm.ActiveMissionId != MissionId)
            {
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = "\"Surprise! It's me — Chief Rao!\"", Duration = 5f });
            }
        }
    }

    /// <summary>Market stall that pops away when rammed or hit hard (section 21 destructibles).</summary>
    public sealed class DestructibleProp : MonoBehaviour
    {
        [SerializeField] private float breakSpeed = 3.5f;
        private bool _broken;

        private void OnCollisionEnter(Collision c)
        {
            if (_broken) return;
            float relSpeed = c.relativeVelocity.magnitude;
            // Rammed by any vehicle (car/bike) or the player's CharacterController.
            bool rammedByPlayerOrCar = c.collider.GetComponentInParent<VehicleBase>() != null ||
                                       c.collider.GetComponentInParent<CharacterController>() != null;
            if (relSpeed < breakSpeed || !rammedByPlayerOrCar) return;

            _broken = true;
            // Anime poof + comic popup.
            HitFx.ComicPopup(transform.position + Vector3.up, "SMASH!", 1.2f, new Color(1f, 0.6f, 0.3f));
            StartCoroutine(Poof());
        }

        private System.Collections.IEnumerator Poof()
        {
            Vector3 s = transform.localScale;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.Lerp(s, Vector3.zero, t / 0.3f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
