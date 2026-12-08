using UnityEngine;
using UnityEngine.InputSystem;

namespace Sheru.Data
{
    /// <summary>
    /// Playable avatar definition (section 4). Instances are created in code by
    /// AvatarRegistry so the game runs with zero art/data assets; designers can later
    /// author .asset files via Create → Sheru → Avatar to override.
    /// </summary>
    [CreateAssetMenu(fileName = "Avatar", menuName = "Sheru/Avatar")]
    public class AvatarData : ScriptableObject
    {
        public string id = "sheru";
        public string displayName = "Sheru Bhai";

        [Header("Locomotion")]
        public float walkSpeed = 2.5f;
        public float runSpeed = 6.5f;
        public float jumpPower = 9f;
        public bool hasDoubleJump;
        public bool hasWallRun;
        public float slideBoost = 8.5f;

        [Header("Combat")]
        public float meleeDamageMultiplier = 1f;
        public float abilityDamageMultiplier = 1f;
        public float maxHealth = 100f;

        [Header("Visual theme (procedural placeholder visuals)")]
        public Color bodyColor = new Color(0.95f, 0.75f, 0.2f);
        public Color hairColor = new Color(1f, 0.85f, 0.2f);
        public Color coatColor = new Color(0.15f, 0.12f, 0.1f);

        [Header("Special")]
        [Tooltip("Primary special ability id (AbilityData), e.g. 'sheru_roar'.")]
        public string primaryAbilityId = "sheru_roar";
        public string[] abilityIds;
    }

    /// <summary>Static code-defined roster (section 4) — extendable without assets.</summary>
    public static class AvatarRegistry
    {
        private static AvatarData[] _all;

        public static AvatarData[] All
        {
            get
            {
                if (_all != null) return _all;
                _all = new[]
                {
                    Make("sheru", "Sheru Bhai", 6.5f, 9f, false, false, "sheru_roar",
                         new Color(0.95f,0.75f,0.2f), new Color(1f,0.85f,0.2f)),
                    Make("chhota", "Chhota Sheru", 7.4f, 10.5f, true, true, "lion_dash",
                         new Color(1f,0.7f,0.3f), new Color(1f,0.9f,0.3f)),
                    Make("tiger_didi", "Tiger Didi", 6.4f, 9f, false, false, "golden_aura",
                         new Color(1f,0.5f,0.25f), new Color(1f,0.35f,0.2f)),
                    Make("professor", "Professor Bhai", 5.8f, 8.4f, false, false, "hack_pulse",
                         new Color(0.5f,0.85f,1f), new Color(0.3f,0.7f,1f)),
                    Make("bulldozer", "Bulldozer", 5.2f, 8f, false, false, "ground_slam",
                         new Color(0.55f,0.55f,0.6f), new Color(0.4f,0.4f,0.45f)),
                    Make("shadow_billi", "Shadow Billi", 7f, 9.4f, false, false, "cloak",
                         new Color(0.35f,0.3f,0.5f), new Color(0.55f,0.45f,0.8f)),
                    Make("captain_wings", "Captain Wings", 6.2f, 9f, false, false, "wing_glide",
                         new Color(0.85f,0.9f,1f), new Color(1f,1f,1f)),
                };
                return _all;
            }
        }

        public static AvatarData Get(string id)
        {
            foreach (var a in All) if (a.id == id) return a;
            return All[0];
        }

        private static AvatarData Make(string id, string name, float run, float jump,
            bool dblJump, bool wallRun, string ability, Color body, Color hair)
        {
            var a = ScriptableObject.CreateInstance<AvatarData>();
            a.id = id; a.displayName = name;
            a.runSpeed = run; a.jumpPower = jump;
            a.hasDoubleJump = dblJump; a.hasWallRun = wallRun;
            a.primaryAbilityId = ability;
            a.abilityIds = new[] { ability };
            a.bodyColor = body; a.hairColor = hair;
            a.name = $"Avatar_{id}";
            return a;
        }
    }
}
