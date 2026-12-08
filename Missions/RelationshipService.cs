using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Missions
{
    /// <summary>
    /// NPC relationships (section 6): Stranger → Friend → Partner → Family.
    /// Higher levels unlock secret missions, discounts, gifts, special vehicles.
    /// Persisted through SaveData.npcRelationships via MissionContributor.
    /// </summary>
    public sealed class RelationshipService
    {
        private static RelationshipService _instance;
        public static RelationshipService Instance => _instance ??= new RelationshipService();

        private static readonly int[] Thresholds = { 0, 30, 80, 150 }; // points per level

        private readonly Dictionary<string, int> _points = new Dictionary<string, int>(32);

        public int GetPoints(string npcId) => _points.TryGetValue(npcId, out var p) ? p : 0;

        public RelationshipLevel GetLevel(string npcId)
        {
            int p = GetPoints(npcId);
            var level = RelationshipLevel.Stranger;
            for (int i = 0; i < Thresholds.Length; i++)
                if (p >= Thresholds[i]) level = (RelationshipLevel)i;
            return level;
        }

        public void Add(string npcId, int points)
        {
            if (string.IsNullOrEmpty(npcId) || points <= 0) return;
            var before = GetLevel(npcId);
            _points[npcId] = GetPoints(npcId) + points;
            var after = GetLevel(npcId);

            EventBus.Publish(new RelationshipChangedEvent
            { NpcId = npcId, Level = (int)after, Points = _points[npcId] });

            if (after != before)
            {
                var npc = NPCData.Get(npcId);
                EventBus.Publish(new ToastRequestedEvent
                { MessageKey = $"{npc.displayName}: {after}!", Duration = 3f });
            }
        }

        public bool Meets(string npcId, int minLevel) => (int)GetLevel(npcId) >= minLevel;

        // --- persistence ---
        public List<NpcRelationshipSaveState> Export()
        {
            var list = new List<NpcRelationshipSaveState>();
            foreach (var kv in _points)
                list.Add(new NpcRelationshipSaveState { npcId = kv.Key, relationshipPoints = kv.Value,
                    relationshipLevel = (int)GetLevel(kv.Key) });
            return list;
        }

        public void Import(List<NpcRelationshipSaveState> list)
        {
            _points.Clear();
            if (list == null) return;
            foreach (var r in list) if (!string.IsNullOrEmpty(r.npcId)) _points[r.npcId] = r.relationshipPoints;
        }
    }
}
