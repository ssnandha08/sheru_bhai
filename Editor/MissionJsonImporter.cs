using System.IO;
using Sheru.Data;
using Sheru.Missions;
using UnityEditor;
using UnityEngine;

namespace Sheru.EditorTools
{
    /// <summary>
    /// Imports mission JSON (section 16: "ScriptableObjects and optional JSON import")
    /// into a MissionData asset. Menu: Sheru → Import Mission JSON.
    /// The shipped Content/mama_rani_biryani_run.json is the reference format.
    /// </summary>
    public static class MissionJsonImporter
    {
        [MenuItem("Sheru/Import Mission JSON…")]
        public static void Import()
        {
            string path = EditorUtility.OpenFilePanel("Import mission JSON",
                Path.Combine(Application.dataPath, "../Content"), "json");
            if (string.IsNullOrEmpty(path)) return;

            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<MissionJsonDto>(json);
            if (data == null || string.IsNullOrEmpty(data.id))
            {
                EditorUtility.DisplayDialog("Sheru", "Invalid mission JSON (missing id).", "OK");
                return;
            }

            var asset = ScriptableObject.CreateInstance<MissionData>();
            asset.id = data.id;
            asset.title = data.title;
            asset.giverNpcId = data.giverNpcId;
            asset.type = System.Enum.TryParse<MissionType>(data.type, out var t) ? t : MissionType.Delivery;
            asset.description = data.description;
            asset.hint = data.hint;
            asset.timeLimitSeconds = data.timeLimitSeconds;
            asset.difficulty = data.difficulty;
            asset.repeatable = data.repeatable;
            asset.nextMissionId = data.nextMissionId;
            asset.cutsceneBefore = data.cutsceneBefore;
            asset.cutsceneAfter = data.cutsceneAfter;
            asset.prerequisites = data.prerequisites ?? new string[0];
            asset.failConditions = data.failConditions ?? new string[0];
            asset.minRelationshipLevel = data.minRelationshipLevel;

            asset.objectives = new MissionObjective[data.objectives.Length];
            for (int i = 0; i < data.objectives.Length; i++)
            {
                var o = data.objectives[i];
                asset.objectives[i] = new MissionObjective
                {
                    description = o.description,
                    type = System.Enum.TryParse<ObjectiveType>(o.type, out var ot) ? ot : ObjectiveType.GoTo,
                    targetId = o.targetId,
                    count = Mathf.Max(1, o.count),
                    isCheckpoint = o.isCheckpoint
                };
            }

            if (data.rewards != null)
            {
                asset.rewards = new MissionRewards
                {
                    lionCoins = data.rewards.lionCoins,
                    relationshipPoints = data.rewards.relationshipPoints,
                    relationshipNpcId = data.rewards.relationshipNpcId,
                    unlockVehicleId = data.rewards.unlockVehicleId,
                    unlockFastTravelId = data.rewards.unlockFastTravelId,
                    xp = data.rewards.xp,
                    skillPoints = data.rewards.skillPoints,
                    unlockMissionId = data.rewards.unlockMissionId
                };
            }

            string outDir = "Assets/_Game/Data/Missions";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string outPath = AssetDatabase.GenerateUniqueAssetPath($"{outDir}/{data.id}.asset");
            AssetDatabase.CreateAsset(asset, outPath);
            AssetDatabase.SaveAssets();
            MissionData.Register(asset);

            Debug.Log($"[SHERU] Imported mission '{data.id}' → {outPath}");
            EditorUtility.DisplayDialog("Sheru", $"Imported '{data.title}' as\n{outPath}", "OK");
        }
    }

    // --- DTOs matching Content/*.json (section 16 fields) ---
    [System.Serializable] public class MissionJsonDto
    {
        public string id, title, giverNpcId, type, description, hint;
        public string[] prerequisites, failConditions;
        public int minRelationshipLevel;
        public float timeLimitSeconds;
        public int difficulty;
        public bool repeatable;
        public string nextMissionId, cutsceneBefore, cutsceneAfter;
        public ObjectiveDto[] objectives;
        public RewardsDto rewards;
    }

    [System.Serializable] public class ObjectiveDto
    {
        public string description, type, targetId;
        public int count;
        public bool isCheckpoint, optional;
    }

    [System.Serializable] public class RewardsDto
    {
        public int lionCoins, relationshipPoints, xp, skillPoints;
        public string relationshipNpcId, unlockVehicleId, unlockAvatarId, unlockFastTravelId, unlockMissionId;
    }
}
