using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// Mission state machine (section 6/16): Locked → Available → Active → Completed/Failed.
    /// Tracks objectives, timers, checkpoints/retry, pinning, reward grants (via
    /// MissionRewardGrantedEvent so every system reacts without hard references),
    /// relationship bumps and save persistence.
    /// </summary>
    public sealed class MissionManager : MonoBehaviour, ISaveContributor
    {
        public static MissionManager Instance { get; private set; }

        private readonly Dictionary<string, MissionState> _states = new Dictionary<string, MissionState>(128);
        private readonly Dictionary<string, int> _objectiveIndex = new Dictionary<string, int>(64);
        private readonly Dictionary<string, float> _timeLeft = new Dictionary<string, float>(16);

        private string _activeId = "";
        private string _pinnedId = "";
        private float _trackTimer;
        private readonly Dictionary<string, Vector3> _checkpoints = new Dictionary<string, Vector3>(16);
        private readonly Dictionary<string, int> _remaining = new Dictionary<string, int>(64);

        public string ActiveMissionId => _activeId;
        public string PinnedMissionId => _pinnedId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[MissionManager]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<MissionManager>();
        }

        private void Awake()
        {
            MissionData.EnsureDefaults();
            Instance = this;
            SaveRegistry.Register(this);

            foreach (var m in MissionData.All)
            {
                _states[m.id] = MissionState.Locked;
                _objectiveIndex[m.id] = 0;
            }
            RefreshAvailability();
        }

        // ------------------------------------------------------------ queries

        public MissionState GetState(string id) => _states.TryGetValue(id, out var s) ? s : MissionState.Locked;

        public void SetState(string id, MissionState s)
        {
            _states[id] = s;
            EventBus.Publish(new MissionStateChangedEvent { MissionId = id, State = s.ToString() });
        }

        /// <summary>Locked missions whose prerequisites/relationships are met become Available.</summary>
        public void RefreshAvailability()
        {
            foreach (var m in MissionData.All)
            {
                if (GetState(m.id) != MissionState.Locked) continue;
                if (m.prerequisites != null)
                {
                    bool met = true;
                    foreach (var pre in m.prerequisites)
                        if (GetState(pre) != MissionState.Completed) { met = false; break; }
                    if (!met) continue;
                }
                if (m.minRelationshipLevel > 0 &&
                    !RelationshipService.Instance.Meets(m.giverNpcId, m.minRelationshipLevel)) continue;

                SetState(m.id, MissionState.Available);
            }
        }

        // ------------------------------------------------------------ lifecycle

        public bool Activate(string missionId)
        {
            var m = MissionData.Get(missionId);
            if (m == null) return false;
            var st = GetState(missionId);
            if (st == MissionState.Active) return true;
            if (st == MissionState.Completed && !m.repeatable) return false;
            if (st == MissionState.Locked) return false;

            if (_activeId != "" && _activeId != missionId) Fail(_activeId, "Superseded");

            SetState(missionId, MissionState.Active);
            _activeId = missionId;
            _objectiveIndex[missionId] = 0;
            if (m.timeLimitSeconds > 0f) _timeLeft[missionId] = m.timeLimitSeconds;
            _checkpoints.Clear();

            // Runtime remaining-counts (never mutate the SO — it may be an authored asset).
            for (int i = 0; i < m.objectives.Length; i++)
                _remaining[$"{missionId}:{i}"] = Mathf.Max(1, m.objectives[i].count);

            EventBus.Publish(new MissionStartedEvent { MissionId = missionId, Title = m.title, GiverNpcId = m.giverNpcId });
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"MISSION: {m.title}", Duration = 3f });
            TrackObjective(force: true);
            return true;
        }

        /// <summary>Progress reporting from gameplay systems (section 6).</summary>
        public void Report(ObjectiveType type, string targetId = "", int amount = 1)
        {
            if (string.IsNullOrEmpty(_activeId)) return;
            var m = MissionData.Get(_activeId);
            if (m == null) return;
            int idx = Mathf.Clamp(_objectiveIndex[_activeId], 0, m.objectives.Length - 1);
            var obj = m.objectives[idx];
            if (obj.type != type) return;
            // Target filter — skipped when the reporter passes an empty targetId
            // (generic proximity driver) or for Deliver/Collect progress.
            if (!string.IsNullOrEmpty(obj.targetId) && !string.IsNullOrEmpty(targetId) &&
                obj.targetId != targetId &&
                type != ObjectiveType.Deliver && type != ObjectiveType.Collect) return;

            string key = $"{_activeId}:{idx}";
            int left = _remaining.TryGetValue(key, out var r) ? r : obj.count;
            left -= amount;
            _remaining[key] = left;
            if (left > 0) { TrackObjective(force: true); return; }
            AdvanceObjective();
        }

        private void AdvanceObjective()
        {
            var m = MissionData.Get(_activeId);
            if (m == null) return;

            int idx = _objectiveIndex[_activeId];
            var obj = m.objectives[idx];

            if (obj.isCheckpoint && FocusTarget.Current != null)
                _checkpoints[_activeId] = FocusTarget.Current.position;

            idx++;
            _objectiveIndex[_activeId] = idx;

            if (idx >= m.objectives.Length)
            {
                EventBus.Publish(new ObjectiveAdvancedEvent { MissionId = m.id, ObjectiveIndex = idx, MissionCompleted = true });
                Complete(_activeId);
                return;
            }

            EventBus.Publish(new ObjectiveAdvancedEvent { MissionId = m.id, ObjectiveIndex = idx, MissionCompleted = false });

            // New objective location → waypoint (section 6 route line later).
            var next = m.objectives[idx];
            if (next.location != null)
                EventBus.Publish(new WaypointSetEvent { Position = next.location.ToVector3(), Cleared = false });

            TrackObjective(force: true);
        }

        public void Complete(string missionId)
        {
            var m = MissionData.Get(missionId);
            if (m == null || GetState(missionId) != MissionState.Active) return;

            SetState(missionId, MissionState.Completed);
            if (_activeId == missionId) { _activeId = ""; _timeLeft.Remove(missionId); }
            _timeLeft.Remove(missionId);

            // Grants — every system listens for the primitive event (section 6 rewards).
            var r = m.rewards ?? new MissionRewards();
            EventBus.Publish(new MissionRewardGrantedEvent
            {
                MissionId = missionId,
                LionCoins = r.lionCoins, Xp = r.xp, SkillPoints = r.skillPoints,
                RelationshipPoints = r.relationshipPoints, RelationshipNpcId = r.relationshipNpcId,
                UnlockVehicleId = r.unlockVehicleId, UnlockAvatarId = r.unlockAvatarId,
                UnlockFastTravelId = r.unlockFastTravelId, UnlockMissionId = r.unlockMissionId
            });
            if (r.relationshipPoints > 0)
                RelationshipService.Instance.Add(r.relationshipNpcId, r.relationshipPoints);

            EventBus.Publish(new MissionCompletedEvent { MissionId = missionId, Title = m.title });
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"MISSION COMPLETE: {m.title}", Duration = 4f });
            EventBus.Publish(new WaypointSetEvent { Cleared = true });

            if (m.repeatable) SetState(missionId, MissionState.Available);
            RefreshAvailability();

            // Chain next story mission.
            if (!string.IsNullOrEmpty(m.nextMissionId)) RefreshAvailability();
        }

        public void Fail(string missionId, string reason)
        {
            var m = MissionData.Get(missionId);
            if (m == null || GetState(missionId) != MissionState.Active) return;

            SetState(missionId, MissionState.Failed);
            if (_activeId == missionId) { _activeId = ""; }
            _timeLeft.Remove(missionId);

            EventBus.Publish(new MissionFailedEvent { MissionId = missionId, Reason = reason });
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"MISSION FAILED: {reason}", Duration = 3f });
            EventBus.Publish(new WaypointSetEvent { Cleared = true });
        }

        /// <summary>Retry from last checkpoint (section 6 checkpoint option).</summary>
        public void Retry(string missionId)
        {
            if (GetState(missionId) != MissionState.Failed) return;
            var m = MissionData.Get(missionId);
            if (m == null) return;

            // Rewind to last checkpoint objective.
            int idx = 0;
            for (int i = 0; i < m.objectives.Length; i++)
                if (m.objectives[i].isCheckpoint) idx = i;

            SetState(missionId, MissionState.Active);
            _activeId = missionId;
            _objectiveIndex[missionId] = idx;
            if (m.timeLimitSeconds > 0f) _timeLeft[missionId] = m.timeLimitSeconds;
            if (_checkpoints.TryGetValue(missionId, out var pos) && FocusTarget.Current != null)
                FocusTarget.Current.root.position = pos;

            EventBus.Publish(new MissionStartedEvent { MissionId = missionId, Title = m.title, GiverNpcId = m.giverNpcId });
            TrackObjective(force: true);
        }

        public void Pin(string missionId) => _pinnedId = missionId;
        public void Unpin() => _pinnedId = "";

        // ------------------------------------------------------------ tracking / timer

        private void Update()
        {
            if (string.IsNullOrEmpty(_activeId)) return;
            var m = MissionData.Get(_activeId);
            if (m == null) return;

            // Timer (scaled time → pauses with the game, section 6).
            if (m.timeLimitSeconds > 0f && _timeLeft.TryGetValue(_activeId, out var t))
            {
                t -= Time.deltaTime;
                _timeLeft[_activeId] = t;
                if (t <= 0f) { Fail(_activeId, "Time up!"); return; }
            }

            _trackTimer += Time.deltaTime;
            if (_trackTimer >= 0.5f) { _trackTimer = 0f; TrackObjective(force: false); }
        }

        private void TrackObjective(bool force)
        {
            var m = MissionData.Get(_activeId);
            if (m == null) return;
            int idx = Mathf.Clamp(_objectiveIndex[_activeId], 0, m.objectives.Length - 1);
            var obj = m.objectives[idx];

            string text = obj.description;
            int left = _remaining.TryGetValue($"{_activeId}:{idx}", out var r) ? r : obj.count;
            if (obj.count > 1 && left > 0) text += $" ({left} left)";
            if (m.timeLimitSeconds > 0f && _timeLeft.TryGetValue(_activeId, out var t))
                text += $"\n<color=#FF6B6B>{t / 60f:0}:{t % 60f:00}</color>";

            float dist = -1f;
            Vector3? waypoint = null;
            if (obj.location != null)
            {
                var focus = FocusTarget.Current;
                if (focus != null)
                {
                    dist = Vector3.Distance(focus.position, obj.location.ToVector3());
                    waypoint = obj.location.ToVector3();
                }
            }
            else if (idx > 0 && m.objectives[idx - 1].location != null)
            {
                // keep previous marker until a new one exists
            }

            EventBus.Publish(new ObjectiveUpdatedEvent
            { MissionId = _activeId, ObjectiveText = text, DistanceMeters = dist });

            if (waypoint.HasValue && force)
                EventBus.Publish(new WaypointSetEvent { Position = waypoint.Value, Cleared = false });
        }

        /// <summary>Systems report fail conditions (section 16 failConditions strings).</summary>
        public void ReportFail(string condition)
        {
            if (string.IsNullOrEmpty(_activeId)) return;
            var m = MissionData.Get(_activeId);
            if (m == null || m.failConditions == null) return;
            foreach (var c in m.failConditions)
                if (c == condition) { Fail(_activeId, condition); return; }
        }

        // ------------------------------------------------------------ save (section 15)

        string ISaveContributor.Id => "missions";

        public void Write(SaveData data)
        {
            data.missions.Clear();
            foreach (var kv in _states)
            {
                data.missions.Add(new MissionSaveState
                {
                    missionId = kv.Key,
                    state = kv.Value.ToString(),
                    objectiveIndex = _objectiveIndex.TryGetValue(kv.Key, out var i) ? i : 0,
                    timeRemaining = _timeLeft.TryGetValue(kv.Key, out var t) ? t : -1f,
                    pinned = kv.Key == _pinnedId
                });
            }
            data.activeMissionId = _activeId;
            data.npcRelationships = RelationshipService.Instance.Export();
        }

        public void Read(SaveData data)
        {
            foreach (var s in data.missions)
            {
                if (string.IsNullOrEmpty(s.missionId)) continue;
                if (System.Enum.TryParse<MissionState>(s.state, out var st)) _states[s.missionId] = st;
                _objectiveIndex[s.missionId] = s.objectiveIndex;
                if (s.timeRemaining > 0f) _timeLeft[s.missionId] = s.timeRemaining;
                if (s.pinned) _pinnedId = s.missionId;
            }
            _activeId = data.activeMissionId ?? "";
            RelationshipService.Instance.Import(data.npcRelationships);
            RefreshAvailability();
        }
    }
}
