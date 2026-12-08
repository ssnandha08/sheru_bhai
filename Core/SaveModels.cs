using System;
using System.Collections.Generic;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Core
{
    // ------------------------------------------------------------------
    // Serializable save models (section 15: JSON + encryption, 3 manual slots)
    // Keep this DTO surface stable: bump SaveVersion on breaking changes
    // and implement migration in SaveService.Migrate().
    // ------------------------------------------------------------------

    [Serializable]
    public class SaveData
    {
        public int saveVersion = 1;
        public long savedAtUtcTicks;
        public float playedSeconds;
        public int playerLevel = 1;
        public int playerXp;
        public int lionCoins;
        public long hiddenSpentCounter;   // section 5 "spent" stat
        public bool realisticMoneyMode;   // section 5 toggle persisted per-save

        public string currentAvatarId = "sheru";
        public Vector3Dto position;
        public string currentSceneName = "";

        public List<MissionSaveState> missions = new List<MissionSaveState>();
        public List<string> discoveredFastTravelIds = new List<string>();
        public List<string> ownedVehicleIds = new List<string>();
        public List<string> ownedOutfitPresetIds = new List<string>();
        public List<string> unlockedAvatarIds = new List<string> { "sheru" };
        public List<TerritorySaveState> territories = new List<TerritorySaveState>();
        public List<NpcRelationshipSaveState> npcRelationships = new List<NpcRelationshipSaveState>();
        public DictionaryStringInt skills = new DictionaryStringInt();
        public int[] skillNodesUnlocked = Array.Empty<int>();
        public string activeMissionId = "";
        public int wantedLevel;
        public float dayTimeHours = 8f;

        // --- Empire (section 10) ---
        public List<string> ownedPropertyIds = new List<string>();
        public DictionaryStringInt fortressLevels = new DictionaryStringInt();
        public List<GangSaveState> gangMembers = new List<GangSaveState>();
        public int lionPetLevel = 1;
        public int lionPetHunger = 100;
    }

    [Serializable]
    public class GangSaveState
    {
        public string memberId;
        public string job;        // Defence | Driver | Recruiter | Idle
        public int loyalty;
        public int skillLevel;
    }

    [Serializable]
    public class MissionSaveState
    {
        public string missionId;
        public string state;              // MissionState enum name
        public int objectiveIndex;
        public float timeRemaining = -1f;
        public bool pinned;
    }

    [Serializable]
    public class TerritorySaveState
    {
        public string territoryId;
        public bool owned;
        public int upgradeLevel;
    }

    [Serializable]
    public class NpcRelationshipSaveState
    {
        public string npcId;
        public int relationshipLevel;     // 0 Stranger .. 3 Family
        public int relationshipPoints;
    }

    /// <summary>Serializable dictionary (Unity's serializer does not support Dictionary).</summary>
    [Serializable]
    public class DictionaryStringInt
    {
        public List<string> keys = new List<string>();
        public List<int> values = new List<int>();

        public int Get(string key, int fallback = 0)
        {
            int i = keys.IndexOf(key);
            return i >= 0 ? values[i] : fallback;
        }

        public void Set(string key, int value)
        {
            int i = keys.IndexOf(key);
            if (i >= 0) values[i] = value;
            else { keys.Add(key); values.Add(value); }
        }

        public bool Contains(string key) => keys.Contains(key);
    }

    /// <summary>Wrapper written to disk per slot.</summary>
    [Serializable]
    public class SaveEnvelope
    {
        public int slot;
        public string payloadJson;   // encrypted SaveData JSON (base64 when encryption on)
        public bool encrypted;
        public long savedAtUtcTicks;
        public int saveVersion;
    }
}
