using UnityEngine;

namespace Sheru.Data
{
    /// <summary>Special ability definition (section 8): cooldown, energy cost, effect kind.</summary>
    public enum AbilityEffect { AreaStun, Dash, DamageBuff, Hack, GroundSlam, Invisibility, Glide }

    [CreateAssetMenu(fileName = "Ability", menuName = "Sheru/Ability")]
    public class AbilityData : ScriptableObject
    {
        public string id = "sheru_roar";
        public string displayName = "Sheru Roar";
        [TextArea] public string description = "Area stun around Sheru Bhai.";
        public AbilityEffect effect = AbilityEffect.AreaStun;
        public float cooldownSeconds = 8f;
        public float energyCost = 40f;
        public float radius = 7f;
        public float duration = 2.5f;
        public float power = 1f;
        public Color vfxColor = new Color(1f, 0.85f, 0.2f);

        private static System.Collections.Generic.Dictionary<string, AbilityData> _cache;

        /// <summary>Code-defined default ability set (zero-asset).</summary>
        public static AbilityData Get(string id)
        {
            _cache ??= BuildDefaults();
            return _cache.TryGetValue(id, out var a) ? a : _cache["sheru_roar"];
        }

        private static System.Collections.Generic.Dictionary<string, AbilityData> BuildDefaults()
        {
            var d = new System.Collections.Generic.Dictionary<string, AbilityData>();
            void Add(string id, string name, AbilityEffect fx, float cd, float energy, float radius, Color c)
            {
                var a = ScriptableObject.CreateInstance<AbilityData>();
                a.id = id; a.displayName = name; a.effect = fx;
                a.cooldownSeconds = cd; a.energyCost = energy; a.radius = radius; a.vfxColor = c;
                a.name = $"Ability_{id}";
                d[id] = a;
            }
            Add("sheru_roar", "Sheru Roar", AbilityEffect.AreaStun, 8f, 40f, 7f, new Color(1f, .85f, .2f));
            Add("lion_dash", "Lion Dash", AbilityEffect.Dash, 5f, 25f, 0f, new Color(1f, .8f, .3f));
            Add("claw_storm", "Claw Storm", AbilityEffect.DamageBuff, 12f, 50f, 4f, new Color(1f, .6f, .2f));
            Add("golden_aura", "Golden Aura", AbilityEffect.DamageBuff, 15f, 45f, 0f, new Color(1f, .9f, .3f));
            Add("hack_pulse", "Hack Pulse", AbilityEffect.Hack, 10f, 35f, 12f, new Color(.3f, .9f, 1f));
            Add("ground_slam", "Ground Slam", AbilityEffect.GroundSlam, 9f, 45f, 6f, new Color(.7f, .7f, .75f));
            Add("cloak", "Shadow Cloak", AbilityEffect.Invisibility, 14f, 50f, 0f, new Color(.5f, .4f, .8f));
            Add("wing_glide", "Wing Glide", AbilityEffect.Glide, 4f, 15f, 0f, new Color(.9f, .95f, 1f));
            Add("summon_gang", "Summon Gang", AbilityEffect.GroundSlam, 30f, 80f, 10f, new Color(.9f, .3f, .3f));
            return d;
        }
    }
}
