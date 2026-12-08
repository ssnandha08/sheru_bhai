using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// Generic objective progress driver (sections 6, 16, 17): advances location-based
    /// objectives (GoTo / ReachWaypoint / Deliver-with-location / Collect / TalkTo /
    /// Photograph) by proximity, and Eliminate objectives from kill events.
    /// Mission-specific directors (e.g. BiryaniMissionDirector) layer on top.
    /// </summary>
    public sealed class MissionProgressDriver : MonoBehaviour
    {
        public static MissionProgressDriver Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[MissionProgressDriver]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MissionProgressDriver>();
        }

        private void Awake()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<AbilityTriggeredEvent>(OnAbility);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<AbilityTriggeredEvent>(OnAbility);
        }

        private void OnEnemyDied(EnemyDiedEvent e)
        {
            if (!e.ByPlayer) return;
            MissionManager.Instance?.Report(ObjectiveType.Eliminate, e.Archetype.ToString());
        }

        private void OnAbility(AbilityTriggeredEvent e)
        {
            // "UseAbility" objectives count ability triggers.
            MissionManager.Instance?.Report(ObjectiveType.UseAbility, e.AbilityId);
        }

        private void Update()
        {
            var mm = MissionManager.Instance;
            if (mm == null || string.IsNullOrEmpty(mm.ActiveMissionId)) return;

            var m = MissionData.Get(mm.ActiveMissionId);
            if (m == null) return;

            // Current objective via published state: recompute from manager internals
            // is not exposed — use proximity ONLY when manager reports location via
            // ObjectiveUpdatedEvent distance. Simpler: query active objective index
            // through the manager's public tracking event cache.
            int idx = ActiveObjectiveIndex();
            if (idx < 0 || idx >= m.objectives.Length) return;
            var obj = m.objectives[idx];
            if (obj.location == null) return; // director-driven objectives opt out

            var focus = FocusTarget.Current;
            if (focus == null) return;

            float range = obj.type == ObjectiveType.Photograph ? 18f : 4.5f;
            if ((obj.location.ToVector3() - focus.position).sqrMagnitude <= range * range)
                mm.Report(obj.type, obj.targetId);
        }

        // The manager publishes ObjectiveUpdatedEvent with the mission id; we track
        // the latest index by counting ObjectiveAdvancedEvent since start.
        private int _trackedIndex = -1;
        private string _trackedMission = "";

        private void OnEnable() => EventBus.Subscribe<ObjectiveAdvancedEvent>(OnAdvanced);
        private void OnDisable() => EventBus.Unsubscribe<ObjectiveAdvancedEvent>(OnAdvanced);

        private void OnAdvanced(ObjectiveAdvancedEvent e)
        {
            if (e.MissionId != _trackedMission) return;
            _trackedIndex = e.MissionCompleted ? -1 : e.ObjectiveIndex;
        }

        private void Start()
        {
            EventBus.Subscribe<MissionStartedEvent>(OnStarted);
            EventBus.Subscribe<MissionCompletedEvent>(OnEnded);
            EventBus.Subscribe<MissionFailedEvent>(OnEnded);
        }

        private void OnStarted(MissionStartedEvent e)
        {
            _trackedMission = e.MissionId;
            _trackedIndex = 0;
        }

        private void OnEnded(MissionCompletedEvent e)
        {
            if (_trackedMission == e.MissionId) { _trackedMission = ""; _trackedIndex = -1; }
        }

        private void OnEnded(MissionFailedEvent e)
        {
            if (_trackedMission == e.MissionId) { _trackedMission = ""; _trackedIndex = -1; }
        }

        private int ActiveObjectiveIndex() =>
            MissionManager.Instance != null && MissionManager.Instance.ActiveMissionId == _trackedMission
                ? _trackedIndex
                : -1;
    }
}
