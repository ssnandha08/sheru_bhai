using System;
using UnityEngine;

namespace Sheru.Data
{
    public enum EnemyArchetype { Grunt, Brawler, Sniper, Driver, Riot, Boss }

    /// <summary>Enemy archetype stats (section 8: AI types, multi-phase bosses).</summary>
    [CreateAssetMenu(fileName = "Enemy", menuName = "Sheru/Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string id = "grunt";
        public string displayName = "Street Grunt";
        public EnemyArchetype archetype = EnemyArchetype.Grunt;

        [Header("Stats")]
        public float maxHealth = 40f;
        public float moveSpeed = 3.5f;
        public float damage = 8f;
        public float attackRange = 2f;
        public float attackCooldown = 1.2f;
        public bool ranged;
        public float fireRange = 18f;

        [Header("Boss (section 8 multi-phase)")]
        public bool isBoss;
        [Tooltip("HP fractions where the boss switches phase (e.g. 0.6, 0.3).")]
        public float[] phaseThresholds = Array.Empty<float>();
        public float phaseSpeedBonus = 0.25f;
        public float phaseDamageBonus = 0.4f;

        [Header("Feel")]
        public float stunResistance;          // 0 = stuns fully work
        public Color poofColor = new Color(1f, 0.9f, 0.4f); // anime knock-out colour (no gore)
        public int xpReward = 10;

        private static System.Collections.Generic.Dictionary<string, EnemyData> _defaults;

        public static EnemyData Get(string id)
        {
            _defaults ??= BuildDefaults();
            return _defaults.TryGetValue(id, out var e) ? e : _defaults["grunt"];
        }

        private static System.Collections.Generic.Dictionary<string, EnemyData> BuildDefaults()
        {
            var d = new System.Collections.Generic.Dictionary<string, EnemyData>();
            void Add(string id, string name, EnemyArchetype arch, float hp, float spd, float dmg,
                     bool ranged = false, bool boss = false, float[] phases = null)
            {
                var e = ScriptableObject.CreateInstance<EnemyData>();
                e.id = id; e.displayName = name; e.archetype = arch;
                e.maxHealth = hp; e.moveSpeed = spd; e.damage = dmg;
                e.ranged = ranged; e.isBoss = boss;
                e.phaseThresholds = phases ?? Array.Empty<float>();
                e.name = $"Enemy_{id}";
                d[id] = e;
            }
            Add("grunt", "Street Grunt", EnemyArchetype.Grunt, 40f, 3.5f, 8f);
            Add("brawler", "Lane Brawler", EnemyArchetype.Brawler, 70f, 4.2f, 14f);
            Add("sniper", "Rooftop Sniper", EnemyArchetype.Sniper, 35f, 3f, 16f, ranged: true);
            Add("driver", "Chase Driver", EnemyArchetype.Driver, 50f, 5f, 10f);
            Add("riot", "Riot Shield", EnemyArchetype.Riot, 120f, 2.6f, 12f);
            Add("police_officer", "Police Constable", EnemyArchetype.Grunt, 60f, 4.4f, 6f);
            Add("swat", "SWAT Unit", EnemyArchetype.Riot, 150f, 3.4f, 14f);
            Add("special_agent", "Anime Special Agent", EnemyArchetype.Brawler, 120f, 6.5f, 18f);
            Add("panther_boss", "Panther General", EnemyArchetype.Boss, 400f, 4f, 22f, boss: true,
                phases: new[] { 0.6f, 0.3f });
            Add("final_boss", "Syndicate Chief", EnemyArchetype.Boss, 700f, 4.5f, 28f, boss: true,
                phases: new[] { 0.7f, 0.45f, 0.2f });
            return d;
        }
    }
}
