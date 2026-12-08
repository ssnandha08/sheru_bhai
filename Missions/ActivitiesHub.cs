using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// Open-world activities + retention hooks (sections 11, 18):
    /// bounty board (procedural batch), daily challenge with streak calendar,
    /// casino slots (fake chips, section 11 "no real gambling"), street race
    /// activity (3 checkpoint ghost circuit), and challenge completion tracking.
    /// </summary>
    public sealed class ActivitiesHub : MonoBehaviour
    {
        public static ActivitiesHub Instance { get; private set; }

        // --- daily challenge (section 18) ---
        public string DailyChallengeId { get; private set; } = "";
        public int DailyProgress { get; private set; }
        public int DailyTarget { get; private set; } = 3;
        public int StreakDays { get; private set; }
        private string _lastDayStamp = "";

        // --- race activity (section 11) ---
        private readonly List<Vector3> _raceCheckpoints = new List<Vector3>(4);
        private int _raceIndex;
        private float _raceStartAt;
        private bool _racing;
        private float _bestRaceTime = -1f;

        private int _missionsCompletedToday;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[ActivitiesHub]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ActivitiesHub>();
        }

        private void Awake()
        {
            Instance = this;
            LoadStreak();
            RollDailyIfNeeded();
            _bestRaceTime = PlayerPrefs.GetFloat("sheru.bestRace", -1f);
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionComplete);
            EventBus.Subscribe<StuntScoreEvent>(OnStunt);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionComplete);
            EventBus.Unsubscribe<StuntScoreEvent>(OnStunt);
        }

        // ------------------------------------------------------------ bounty board (section 11)

        /// <summary>Fills the bounty board with N fresh procedural jobs.</summary>
        public List<MissionData> RefreshBountyBoard(int count = 3)
        {
            int level = Player.PlayerProgression.Instance != null ? Player.PlayerProgression.Instance.Level : 1;
            var list = ProceduralMissionGenerator.GenerateBatch(count, level);
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"Bounty board refreshed: {count} new jobs!", Duration = 2.5f });
            return list;
        }

        // ------------------------------------------------------------ daily challenge (section 18)

        private void RollDailyIfNeeded()
        {
            string today = System.DateTime.UtcNow.ToString("yyyyMMdd");
            if (_lastDayStamp == today) return;

            // Streak: previous day rolled → +1, gap > 1 day → reset.
            if (!string.IsNullOrEmpty(_lastDayStamp))
            {
                var prev = System.DateTime.ParseExact(_lastDayStamp, "yyyyMMdd", null);
                int gap = (System.DateTime.UtcNow - prev).Days;
                StreakDays = gap == 1 ? StreakDays + 1 : 1;
            }
            else StreakDays = 1;

            _lastDayStamp = today;
            PlayerPrefs.SetString("sheru.dailyStamp", today);
            PlayerPrefs.SetInt("sheru.streak", StreakDays);
            PlayerPrefs.Save();

            // Roll: complete N missions today (rotating flavour text).
            var challenges = new (string id, int target)[]
            {
                ("complete_missions", 3), ("stunt_points", 1000), ("deliveries", 2)
            };
            var c = challenges[Random.Range(0, challenges.Length)];
            DailyChallengeId = c.id;
            DailyTarget = c.target;
            // Resume mid-day progress if the same challenge was already running.
            DailyProgress = PlayerPrefs.GetInt("sheru.dailyProgress", 0);
            PlayerPrefs.SetString("sheru.dailyId", DailyChallengeId);

            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"Daily (streak {StreakDays}): {ChallengeText()} 0/{DailyTarget}", Duration = 4f });
        }

        private void LoadStreak()
        {
            _lastDayStamp = PlayerPrefs.GetString("sheru.dailyStamp", "");
            StreakDays = PlayerPrefs.GetInt("sheru.streak", 0);
            DailyChallengeId = PlayerPrefs.GetString("sheru.dailyId", "complete_missions");
        }

        public string ChallengeText() => DailyChallengeId switch
        {
            "stunt_points" => "Score stunt points",
            "deliveries" => "Finish delivery jobs",
            _ => "Complete missions"
        };

        private void OnMissionComplete(MissionCompletedEvent e)
        {
            _missionsCompletedToday++;
            if (DailyChallengeId == "complete_missions") BumpDaily();
            else if (DailyChallengeId == "deliveries" && e.Title.Contains("Deliver")) BumpDaily();
            // "stunt_points" bumps from OnStunt.
        }

        private void OnStunt(StuntScoreEvent e)
        {
            if (DailyChallengeId != "stunt_points") return;
            DailyProgress += e.Points;
            PlayerPrefs.SetInt("sheru.dailyProgress", DailyProgress);
            PlayerPrefs.Save();
            if (DailyProgress >= DailyTarget)
            {
                DailyProgress = DailyTarget;
                EventBus.Publish(new LionCoinsChangedEvent { Delta = 15, Balance = CurrentCoins() });
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = "DAILY COMPLETE! +15 Lion Coins 🎉", Duration = 3.5f });
            }
        }

        private void BumpDaily()
        {
            DailyProgress++;
            PlayerPrefs.SetInt("sheru.dailyProgress", DailyProgress);
            PlayerPrefs.Save();
            if (DailyProgress == DailyTarget)
            {
                EventBus.Publish(new LionCoinsChangedEvent { Delta = 15, Balance = CurrentCoins() });
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = "DAILY COMPLETE! +15 Lion Coins 🎉", Duration = 3.5f });
            }
            else
            {
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = $"{ChallengeText()}: {DailyProgress}/{DailyTarget}", Duration = 2f });
            }
        }

        private static int CurrentCoins() =>
            Player.PlayerProgression.Instance != null ? Player.PlayerProgression.Instance.LionCoins : 0;

        // ------------------------------------------------------------ casino slots (section 11: fake chips only)

        /// <summary>Three-reel slots with fake chips — pure fun, zero real money (section 19).</summary>
        public void SpinSlots()
        {
            int a = Random.Range(0, 6), b = Random.Range(0, 6), c = Random.Range(0, 6);
            string face(int i) => i switch { 0 => "🍒", 1 => "🍋", 2 => "7️⃣", 3 => "🦁", 4 => "💰", _ => "🌶️" };
            string row = $"{face(a)} {face(b)} {face(c)}";

            if (a == b && b == c)
            {
                EventBus.Publish(new LionCoinsChangedEvent { Delta = 50, Balance = CurrentCoins() + 50 });
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = $"JACKPOT! {row}  +50 fake coins!", Duration = 3f });
            }
            else if (a == b || b == c || a == c)
            {
                EventBus.Publish(new LionCoinsChangedEvent { Delta = 10, Balance = CurrentCoins() + 10 });
                EventBus.Publish(new ToastRequestedEvent { MessageKey = $"Small win {row} +10", Duration = 2f });
            }
            else
            {
                EventBus.Publish(new ToastRequestedEvent { MessageKey = $"Spin: {row}", Duration = 1.5f });
            }
        }

        // ------------------------------------------------------------ street race circuit (section 11)

        /// <summary>Starts a 3-checkpoint sprint race with best-time ghost tracking.</summary>
        public bool StartStreetRace()
        {
            if (_racing) return false;
            var focus = FocusTarget.Current;
            if (focus == null) return false;

            _raceCheckpoints.Clear();
            Vector3 o = focus.position;
            _raceCheckpoints.Add(o + new Vector3(120f, 0f, 0f));
            _raceCheckpoints.Add(o + new Vector3(120f, 0f, 120f));
            _raceCheckpoints.Add(o + new Vector3(0f, 0f, 120f));
            _raceIndex = 0;
            _racing = true;
            _raceStartAt = Time.time;

            EventBus.Publish(new WaypointSetEvent { Position = _raceCheckpoints[0], Cleared = false });
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = "STREET RACE — 3 checkpoints! GO!", Duration = 3f });
            return true;
        }

        private void Update()
        {
            if (!_racing) return;
            var focus = FocusTarget.Current;
            if (focus == null) return;

            if ((focus.position - _raceCheckpoints[_raceIndex]).sqrMagnitude < 8f * 8f)
            {
                _raceIndex++;
                if (_raceIndex >= _raceCheckpoints.Count)
                {
                    float t = Time.time - _raceStartAt;
                    _racing = false;
                    EventBus.Publish(new WaypointSetEvent { Cleared = true });
                    bool best = _bestRaceTime < 0f || t < _bestRaceTime;
                    if (best)
                    {
                        _bestRaceTime = t;
                        PlayerPrefs.SetFloat("sheru.bestRace", t);
                        PlayerPrefs.Save();
                    }
                    EventBus.Publish(new LionCoinsChangedEvent { Delta = 20, Balance = CurrentCoins() + 20 });
                    EventBus.Publish(new ToastRequestedEvent
                    { MessageKey = $"FINISH! {t:0.00}s{(best ? " — NEW BEST!" : $" (best {_bestRaceTime:0.00}s)")}", Duration = 4f });
                    return;
                }
                EventBus.Publish(new WaypointSetEvent { Position = _raceCheckpoints[_raceIndex], Cleared = false });
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = $"Checkpoint {_raceIndex}/3!", Duration = 1.5f });
            }

            // Race timeout → fail softly (section 11 fun first).
            if (Time.time - _raceStartAt > 90f)
            {
                _racing = false;
                EventBus.Publish(new WaypointSetEvent { Cleared = true });
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Race over — time's up!", Duration = 2.5f });
            }
        }

        public float BestRaceTime => _bestRaceTime;
        public bool IsRacing => _racing;
    }
}
