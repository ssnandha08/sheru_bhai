using Sheru.Core;
using Sheru.Data;
using TMPro;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// Mission-giver NPC in the world (section 6): floating "!" colour-coded by role
    /// (yellow=story, blue=side, green=repeatable, red=booss/danger), proximity Talk
    /// via Interact, incoming phone calls for newly available missions.
    /// </summary>
    public sealed class NPCGiver : MonoBehaviour
    {
        public string NpcId { get; private set; }

        private TextMeshPro _exclam, _nameLabel;
        private Color _roleColor;
        private bool _playerNear;
        private bool _callPending;
        private string _callMissionId = "";

        public static NPCGiver Spawn(string npcId, Vector3 position)
        {
            var npc = NPCData.Get(npcId);

            var root = new GameObject($"NPC_{npc.id}");
            root.transform.position = position;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.9f, 0.4f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = npc.worldBodyColor;
            body.GetComponent<Renderer>().sharedMaterial = mat;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            head.transform.localScale = Vector3.one * 0.4f;
            head.GetComponent<Renderer>().sharedMaterial = mat;

            var giver = root.AddComponent<NPCGiver>();
            giver.Init(npc);
            return giver;
        }

        private void Init(NPCData npc)
        {
            NpcId = npc.id;
            _roleColor = npc.role switch
            {
                NpcRole.Story => new Color(1f, 0.85f, 0.2f),   // yellow main
                NpcRole.Side => new Color(0.4f, 0.75f, 1f),    // blue side
                NpcRole.Repeatable => new Color(0.4f, 1f, 0.5f), // green repeatable
                NpcRole.Boss => new Color(1f, 0.35f, 0.3f),    // red danger
                _ => new Color(1f, 0.6f, 0.9f)
            };

            // Floating "!" marker (section 6).
            var markGo = new GameObject("Marker");
            markGo.transform.SetParent(transform, false);
            markGo.transform.localPosition = new Vector3(0f, 2.7f, 0f);
            _exclam = markGo.AddComponent<TextMeshPro>();
            _exclam.text = "!";
            _exclam.fontSize = 7f;
            _exclam.alignment = TextAlignmentOptions.Center;
            _exclam.color = _roleColor;

            // Name plate
            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(transform, false);
            nameGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            _nameLabel = nameGo.AddComponent<TextMeshPro>();
            _nameLabel.text = npc.displayName;
            _nameLabel.fontSize = 2.2f;
            _nameLabel.alignment = TextAlignmentOptions.Center;
            _nameLabel.color = Color.white;

            UpdateMarker();
        }

        private void Update()
        {
            // Billboard markers to camera.
            var cam = Camera.main;
            if (cam != null)
            {
                if (_exclam != null) _exclam.transform.rotation = Quaternion.LookRotation(_exclam.transform.position - cam.transform.position);
                if (_nameLabel != null) _nameLabel.transform.rotation = Quaternion.LookRotation(_nameLabel.transform.position - cam.transform.position);
            }

            // Proximity talk (section 6: walk near → Talk button = Interact).
            var focus = FocusTarget.Current;
            bool wasNear = _playerNear;
            _playerNear = focus != null &&
                         (focus.position - transform.position).sqrMagnitude < 3.5f * 3.5f &&
                         focus.root.GetComponent<CharacterController>() != null; // only on foot

            if (_playerNear && !wasNear)
                EventBus.Publish(new ToastRequestedEvent { MessageKey = $"Talk to {NPCData.Get(NpcId).displayName} (USE)", Duration = 2f });

            if (_playerNear && MergedInput.Current.Interact)
            {
                string missionId = PickMissionToOffer();
                EventBus.Publish(new DialogueRequestEvent { NpcId = NpcId, MissionId = missionId });
            }

            // Gentle idle bob.
            transform.position += Vector3.up * (Mathf.Sin(Time.time * 2.2f + NpcId.GetHashCode()) * 0.0006f);

            if (_callPending) TickCall();
        }

        /// <summary>Pick the best mission this giver can offer right now.</summary>
        private string PickMissionToOffer()
        {
            var mm = MissionManager.Instance;
            if (mm == null) return "";
            string best = "";
            foreach (var m in MissionData.All)
            {
                if (m.giverNpcId != NpcId) continue;
                var st = mm.GetState(m.id);
                if (st == MissionState.Available) { best = m.id; break; }          // story first via registry order
                if (st == MissionState.Active) best = m.id;
                if (st == MissionState.Failed) best = m.id;                        // offer retry
            }
            return best;
        }

        private void UpdateMarker()
        {
            if (_exclam == null) return;
            var mm = MissionManager.Instance;
            bool hasOffer = false;
            bool hasActive = false;
            foreach (var m in MissionData.All)
            {
                if (m.giverNpcId != NpcId) continue;
                var st = mm != null ? mm.GetState(m.id) : MissionState.Locked;
                if (st == MissionState.Available) hasOffer = true;
                if (st == MissionState.Active) hasActive = true;
            }
            _exclam.enabled = hasOffer;
            if (hasActive) { _exclam.text = "?"; _exclam.color = new Color(0.6f, 0.9f, 1f); }
            else { _exclam.text = "!"; _exclam.color = _roleColor; }
        }

        private void OnEnable() => EventBus.Subscribe<MissionStateChangedEvent>(OnMissionState);
        private void OnDisable() => EventBus.Unsubscribe<MissionStateChangedEvent>(OnMissionState);

        private void OnMissionState(MissionStateChangedEvent e)
        {
            UpdateMarker();

            // Section 6: NPCs phone the player when a NEW mission becomes available.
            if (e.State != nameof(MissionState.Available)) return;
            var m = MissionData.Get(e.MissionId);
            if (m == null || m.giverNpcId != NpcId) return;
            if (Random.value > 0.55f) return; // not every mission calls

            _callMissionId = e.MissionId;
            _callPending = true;
        }

        private float _callAt;

        private void TickCall()
        {
            if (_callAt <= 0f) { _callAt = Time.unscaledTime + 3f; return; }
            if (Time.unscaledTime < _callAt) return;
            _callPending = false;
            _callAt = 0f;
            EventBus.Publish(new PhoneCallEvent { NpcId = NpcId, MissionId = _callMissionId });
        }
    }
}
