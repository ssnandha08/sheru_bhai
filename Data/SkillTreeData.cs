using System;
using UnityEngine;

namespace Sheru.Data
{
    public enum SkillBranch { Fighting, Driving, Flying, Stealth, Leadership }

    /// <summary>One skill node (section 8: 5 branches × 20 nodes = 100).</summary>
    [Serializable]
    public class SkillNode
    {
        public int id;                 // unique 0..99
        public SkillBranch branch;
        public int tier;               // 0 = root … 4
        public string title;
        public string description;
        public int costPoints = 1;
        public int prerequisiteId = -1;
        public StatModifier stat;
    }

    public enum StatModType { RunSpeedPct, MeleeDamagePct, AbilityCooldownPct, MaxHealthPct,
        VehicleSpeedPct, StealthPct, WantedDecayPct, GangLoyaltyPct }

    [Serializable]
    public class StatModifier
    {
        public StatModType type;
        public float value; // e.g. 0.10 = +10 %
    }

    /// <summary>100-node skill tree (section 8). Generated in code; designers can author an asset later.</summary>
    [CreateAssetMenu(fileName = "SkillTree", menuName = "Sheru/Skill Tree")]
    public class SkillTreeData : ScriptableObject
    {
        public SkillNode[] nodes = Array.Empty<SkillNode>();

        private static SkillTreeData _runtime;

        public static SkillTreeData Instance
        {
            get
            {
                if (_runtime != null) return _runtime;
                _runtime = CreateInstance<SkillTreeData>();
                _runtime.name = "SkillTree (generated)";
                _runtime.nodes = Generate(100);
                return _runtime;
            }
        }

        private static SkillNode[] Generate(int total)
        {
            var nodes = new SkillNode[total];
            var branches = (SkillBranch[])Enum.GetValues(typeof(SkillBranch));
            string[] titles =
            {
                "Iron Fists", "Fast Hands", "Combo Master", "Finisher Flow", "Tank Body",
                "Drift King", "Nitro Saver", "Handbrake Pro", "Stunt Attitude", "Garage Tuner",
                "Steady Wings", "Loop Master", "Landing Gear", "Sky Racing", "Cloud Hopper",
                "Shadow Step", "Silent Feet", "Vanish Trick", "Backstab Grace", "Ghost Mode",
                "Crew Captain", "Loyalty Coach", "Territory Brain", "Fortress Builder", "Lion Tamer"
            };

            for (int i = 0; i < total; i++)
            {
                int branchIdx = i / 20;                 // 20 nodes per branch
                int withinBranch = i % 20;
                int tier = withinBranch / 4;             // 4 nodes per tier, 5 tiers

                var node = new SkillNode
                {
                    id = i,
                    branch = branches[branchIdx],
                    tier = tier,
                    title = titles[withinBranch] + (tier > 0 ? $" {tier + 1}" : ""),
                    description = $"Unlocks {titles[withinBranch]} perk (tier {tier + 1}).",
                    costPoints = 1 + tier / 2,
                    prerequisiteId = tier == 0 ? -1 : i - 4, // previous tier node in same branch
                    stat = new StatModifier
                    {
                        type = StatForBranch(branches[branchIdx]),
                        value = 0.04f + tier * 0.02f
                    }
                };
                nodes[i] = node;
            }
            return nodes;
        }

        private static StatModType StatForBranch(SkillBranch b) => b switch
        {
            SkillBranch.Fighting => StatModType.MeleeDamagePct,
            SkillBranch.Driving => StatModType.VehicleSpeedPct,
            SkillBranch.Flying => StatModType.AbilityCooldownPct, // steady hands → faster ability cycle
            SkillBranch.Stealth => StatModType.StealthPct,
            _ => StatModType.GangLoyaltyPct
        };
    }
}
