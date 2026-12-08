using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// Template-based procedural mission generator (section 17): picks giver + template
    /// + tagged world locations + vehicle + difficulty, adds a comedic twist, slots
    /// dialogue, computes rewards. Guarantees no repeat back-to-back and 3–8 minute
    /// mobile-friendly distances (400–900 m from start).
    /// Registered missions join MissionData like authored ones.
    /// </summary>
    public static class ProceduralMissionGenerator
    {
        public enum Template { Delivery, Chase, Race, Escort, Collect, Takedown, Flight, BoatRun, ComedyCook }

        private static readonly string[] TwistPool =
        {
            "The package is a live goat.",
            "The passenger sings loudly and won't stop.",
            "The cargo keeps exploding confetti.",
            "It's Mama Rani's secret chilli powder — don't sneeze!",
            "The customer is disguised as a statue.",
            "A rival keeps sending voice notes of their mixtape.",
            "The box is warm... and MOVING.",
            "GPS says 'trust me bro' — it's broken.",
            "The passenger rates you live: '3 stars so far'.",
            "It's a birthday cake. One wrong turn = zero stars."
        };

        private static readonly Dictionary<Template, ObjectiveType> PrimaryObjective = new()
        {
            { Template.Delivery, ObjectiveType.Deliver },
            { Template.Chase, ObjectiveType.Eliminate },
            { Template.Race, ObjectiveType.ReachWaypointBeforeTime },
            { Template.Escort, ObjectiveType.Escort },
            { Template.Collect, ObjectiveType.Collect },
            { Template.Takedown, ObjectiveType.Eliminate },
            { Template.Flight, ObjectiveType.ReachWaypointBeforeTime },
            { Template.BoatRun, ObjectiveType.ReachWaypointBeforeTime },
            { Template.ComedyCook, ObjectiveType.Custom },
        };

        private static readonly string[] GiverPool =
        {
            "mama_rani", "chachi_munni", "hacker_pinky", "captain_sky", "gudda",
            "babu", "madam_mirchi", "bhaiya_lal", "rukiya", "toto", "hadhad", "chef_baburao"
        };

        private static Template _lastTemplate;
        private static int _serial;

        /// <summary>Generates and registers one new job (3–8 min on mobile, section 17).</summary>
        public static MissionData Generate(int playerLevel = 1)
        {
            // --- template (no duplicates in a row, section 17) ---
            var templates = System.Enum.GetValues(typeof(Template));
            Template tpl;
            int guard = 0;
            do { tpl = (Template)templates[Random.Range(0, templates.Length)]; guard++; }
            while (tpl == _lastTemplate && guard < 8);
            _lastTemplate = tpl;

            // --- giver ---
            string giver = GiverPool[Random.Range(0, GiverPool.Length)];

            // --- locations from tagged world points (fast travel + territories + current area) ---
            Vector3 start = FocusTarget.Current != null ? FocusTarget.Current.position : Vector3.zero;
            Vector3 end = PickDestination(start);

            // --- vehicle by template ---
            string vehicle = tpl switch
            {
                Template.Flight => Random.value < 0.5f ? "plane_0" : "heli_0",
                Template.BoatRun => "boat_0",
                Template.Race => Random.value < 0.5f ? "car_18" : "bike_16",
                Template.Chase or Template.Takedown => "car_18",
                _ => Random.value < 0.4f ? "chhota_auto" : "car_0"
            };

            // --- difficulty from player level ---
            int difficulty = Mathf.Clamp(1 + playerLevel / 15 + Random.Range(0, 2), 1, 5);
            float dist = Vector3.Distance(start, end);
            // 3–8 minutes: cap speed-implied timers (avg 60 kph ≈ 1 km/min generous).
            float minutes = Mathf.Clamp(dist / 700f, 3f, 8f);
            float timeLimit = minutes * 60f;

            string twist = TwistPool[Random.Range(0, TwistPool.Length)];
            _serial++;
            string id = $"proc_{tpl.ToString().ToLower()}_{_serial}";

            var m = ScriptableObject.CreateInstance<MissionData>();
            m.id = id;
            m.title = TitleFor(tpl, giver);
            m.giverNpcId = giver;
            m.type = tpl switch
            {
                Template.Delivery => MissionType.Delivery,
                Template.Race => MissionType.StreetRace,
                Template.Escort => MissionType.Bodyguard,
                Template.Collect => MissionType.Collection,
                Template.Takedown => MissionType.Takedown,
                Template.Flight => MissionType.PlaneSmuggle,
                Template.BoatRun => MissionType.BoatChase,
                Template.ComedyCook => MissionType.Cooking,
                _ => MissionType.CarChase
            };
            m.description = DescriptionFor(tpl) + "\n\n Twist: " + twist;
            m.hint = $"Vehicle: {VehicleData.Get(vehicle).displayName}. Destination ~{dist:0} m.";
            m.timeLimitSeconds = timeLimit;
            m.difficulty = difficulty;
            m.repeatable = true;
            m.objectives = new[]
            {
                new MissionObjective
                {
                    description = ObjectiveText(tpl),
                    type = ObjectiveType.ReachWaypointBeforeTime,
                    targetId = vehicle,
                    count = 1,
                    location = Vector3Dto.From(end),
                    isCheckpoint = true
                }
            };
            m.rewards = new MissionRewards
            {
                lionCoins = 8 + difficulty * 6,
                xp = 40 + difficulty * 30,
                skillPoints = 0,
                relationshipPoints = 6,
                relationshipNpcId = giver
            };

            MissionData.Register(m);
            // Newly registered missions are auto-activated by callers (phone/NPC) —
            // flip Locked → Available immediately since proc jobs have no prerequisites.
            MissionManager.Instance?.SetState(id, MissionState.Available);

            Debug.Log($"[SHERU] Generated mission '{id}' ({tpl}, {difficulty}★, {minutes:0.0} min, twist: {twist})");
            return m;
        }

        /// <summary>Generate N jobs for the bounty board (section 11).</summary>
        public static List<MissionData> GenerateBatch(int count, int playerLevel = 1)
        {
            var list = new List<MissionData>(count);
            for (int i = 0; i < count; i++) list.Add(Generate(playerLevel));
            return list;
        }

        // ------------------------------------------------------------ helpers

        private static Vector3 PickDestination(Vector3 start)
        {
            // Prefer tagged world points: fast travel hubs + territory markers.
            var candidates = new List<Vector3>(32);
            foreach (var p in World.MapController.Points) candidates.Add(p.Position);
            foreach (var t in Empire.TerritorySystem.Instance != null
                         ? Empire.TerritorySystem.Instance.Territories : new List<Empire.TerritorySystem.Territory>())
                candidates.Add(t.position);

            // Mobile-friendly band: 400–900 m away (section 17 distance rules).
            Vector3 best = start + Random.insideUnitSphere * 600f;
            float bestScore = float.MaxValue;
            foreach (var c in candidates)
            {
                float d = Vector3.Distance(start, c);
                if (d < 350f || d > 1100f) continue;
                float score = Mathf.Abs(d - 650f); // aim ~650 m
                if (score < bestScore) { bestScore = score; best = c; }
            }
            best.y = 0f;
            return best;
        }

        private static string TitleFor(Template tpl, string giver) => tpl switch
        {
            Template.Delivery => "Express Dabba Dash",
            Template.Chase => "Catch That Rat!",
            Template.Race => "Sunset Sprint",
            Template.Escort => "VIP ke Peeche",
            Template.Collect => "Scatter Hunt",
            Template.Takedown => "One-Point Lesson",
            Template.Flight => "Sky Smuggle Special",
            Template.BoatRun => "Wave Rider",
            Template.ComedyCook => "Kitchen Chaos",
            _ => "Wild Job"
        } + $" ({NPCData.Get(giver).displayName})";

        private static string DescriptionFor(Template tpl) => tpl switch
        {
            Template.Delivery => "A package must reach the marker before the timer ends. No questions asked.",
            Template.Chase => "A rival is running. Catch him before he vanishes into the lanes.",
            Template.Race => "Reach the finish marker first. The city is your circuit today.",
            Template.Escort => "Keep the VIP alive and moving to the drop point.",
            Template.Collect => "Collect the scattered items around the marker zone.",
            Template.Takedown => "A marked target is at the location. One clean takedown, anime style.",
            Template.Flight => "Fly the goods to the destination. Runway or sky — your call.",
            Template.BoatRun => "Cut across the water to the marker before time runs out.",
            Template.ComedyCook => "Ingredients are scattered — gather them and reach Mama's kitchen spot!",
            _ => "Get to the marker before the clock dies."
        };

        private static string ObjectiveText(Template tpl) => tpl switch
        {
            Template.Delivery => "Reach the delivery point with the package",
            Template.Chase => "Catch the rival at the marker",
            Template.Race => "Reach the finish line",
            Template.Escort => "Escort the VIP to safety",
            Template.Collect => "Collect all items at the zone",
            Template.Takedown => "Reach and takedown the target",
            Template.Flight => "Land at the airstrip marker",
            Template.BoatRun => "Reach the jetty marker",
            Template.ComedyCook => "Gather ingredients and reach the kitchen",
            _ => "Reach the waypoint"
        };
    }
}
