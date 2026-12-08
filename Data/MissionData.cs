using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sheru.Data
{
    public enum MissionState { Locked, Available, Active, Completed, Failed }

    public enum MissionType
    {
        Delivery, Taxi, CarChase, StreetRace, CircuitRace, Drift, Bodyguard, Rescue,
        Stealth, Heist, Takedown, GangWar, BossFight, PlaneSmuggle, HelicopterRescue,
        BoatChase, Skydive, Collection, Photography, Cooking, Investigation,
        FortressDefense, Comedy
    }

    public enum ObjectiveType
    {
        GoTo, Collect, Deliver, Eliminate, Survive, EnterVehicle, ExitArea,
        TalkTo, Escort, Photograph, UseAbility, ReachWaypointBeforeTime, Custom
    }

    /// <summary>One objective inside a mission (section 16).</summary>
    [Serializable]
    public class MissionObjective
    {
        public string description = "Go to the marker";
        public ObjectiveType type = ObjectiveType.GoTo;
        public string targetId = "";            // npc id / item id / enemy archetype
        public int count = 1;
        public Vector3Dto location;             // world position (nullable semantics: null = no location)
        public bool optional;
        public bool isCheckpoint;                // retry point (section 16)
    }

    /// <summary>Mission rewards (section 6: unlocks > money).</summary>
    [Serializable]
    public class MissionRewards
    {
        public int lionCoins = 10;
        public int relationshipPoints = 10;
        public string relationshipNpcId = "";
        public string unlockVehicleId = "";
        public string unlockAvatarId = "";
        public string unlockOutfitId = "";
        public string unlockFastTravelId = "";
        public int skillPoints = 1;
        public int xp = 100;
        public string unlockMissionId = "";
    }

    /// <summary>
    /// Mission definition (section 16 full field set). Authorable as .asset or JSON
    /// (MissionImporter, Step 9). Instances generated in code for defaults/proc-gen.
    /// </summary>
    [CreateAssetMenu(fileName = "Mission", menuName = "Sheru/Mission")]
    public class MissionData : ScriptableObject
    {
        public string id = "mama_biryani_run";
        public string title = "Mama Rani's Biryani Run";
        public string giverNpcId = "mama_rani";
        public MissionType type = MissionType.Delivery;
        [TextArea] public string description = "Deliver hot biryani across Old Bazaar.";
        [TextArea] public string hint = "Keep the boxes warm — drive fast but safe!";

        public string[] prerequisites = Array.Empty<string>(); // mission ids
        public int minRelationshipLevel;
        public MissionObjective[] objectives = Array.Empty<MissionObjective>();

        public float timeLimitSeconds = -1f;    // < 0 = none
        public string[] failConditions = Array.Empty<string>();
        public MissionRewards rewards = new MissionRewards();

        public string nextMissionId = "";
        public string cutsceneBefore = "";
        public string cutsceneAfter = "";
        [Range(1, 5)] public int difficulty = 1;
        public bool repeatable;
        public MissionType displayCategory => type;

        private static readonly Dictionary<string, MissionData> Registry = new Dictionary<string, MissionData>();

        public static void Register(MissionData m) { if (m != null) Registry[m.id] = m; }
        public static MissionData Get(string id) => Registry.TryGetValue(id, out var m) ? m : null;
        public static IEnumerable<MissionData> All => Registry.Values;
        public static int Count => Registry.Count;

        /// <summary>Code defaults — extended by JSON importer (Step 9) and proc-gen (Step 12).</summary>
        public static void EnsureDefaults()
        {
            if (Registry.Count > 0) return;

            var biryani = CreateInstance<MissionData>();
            biryani.id = "mama_biryani_run";
            biryani.title = "Mama Rani's Biryani Run";
            biryani.giverNpcId = "mama_rani";
            biryani.type = MissionType.Delivery;
            biryani.description = "Deliver 5 hot biryani boxes across Old Bazaar before they get cold!";
            biryani.hint = "Find a rickshaw. Avoid rival gangs. Last customer is a surprise.";
            biryani.timeLimitSeconds = 240f; // 4:00 per section 21
            biryani.difficulty = 1;
            biryani.failConditions = new[] { "player_down", "rickshaw_wrecked" };
            // 5 boxes → 3 customers (2 + 2 + 1), section 21.
            biryani.objectives = new[]
            {
                new MissionObjective { description = "Take the rickshaw with 5 hot boxes", type = ObjectiveType.EnterVehicle, targetId = "any", isCheckpoint = true },
                new MissionObjective { description = "Deliver 2 boxes to Customer 1", type = ObjectiveType.Deliver, targetId = "box", count = 2, isCheckpoint = true },
                new MissionObjective { description = "Deliver 2 boxes to Customer 2", type = ObjectiveType.Deliver, targetId = "box", count = 2, isCheckpoint = true },
                new MissionObjective { description = "Deliver the last box to the mysterious customer", type = ObjectiveType.Deliver, targetId = "box", count = 1, isCheckpoint = true },
            };
            biryani.rewards = new MissionRewards
            {
                lionCoins = 30, relationshipPoints = 30, relationshipNpcId = "mama_rani",
                unlockVehicleId = "car_46",              // golden rickshaw (section 21)
                unlockFastTravelId = "ft_bazaar",        // Old Bazaar fast travel
                xp = 150, skillPoints = 1, unlockMissionId = "rao_disguise_contact"
            };
            biryani.nextMissionId = "rao_disguise_contact";
            biryani.repeatable = false;
            Register(biryani);

            // Twist mission offered by Chief Rao after the biryani run (section 21).
            var rao = CreateInstance<MissionData>();
            rao.id = "rao_disguise_contact";
            rao.title = "The Disguised Customer";
            rao.giverNpcId = "chief_rao";
            rao.type = MissionType.Investigation;
            rao.description = "Chief Rao was your last customer! Meet him without the heat knowing.";
            rao.hint = "Wear a calm face. Walk, don't run.";
            rao.difficulty = 2;
            rao.objectives = new[]
            {
                new MissionObjective { description = "Meet Chief Rao at the tea stall", type = ObjectiveType.TalkTo, targetId = "chief_rao", isCheckpoint = true },
                new MissionObjective { description = "Snap a photo of the syndicate meeting", type = ObjectiveType.Photograph, targetId = "syndicate_crew", isCheckpoint = true },
            };
            rao.rewards = new MissionRewards { lionCoins = 25, relationshipPoints = 12, relationshipNpcId = "chief_rao", xp = 180, skillPoints = 1 };
            Register(rao);
        }
    }
}
