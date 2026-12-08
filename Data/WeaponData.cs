using System;
using UnityEngine;

namespace Sheru.Data
{
    public enum WeaponKind { Melee, Pistol, Smg, Shotgun, Rifle, Throwable, Launcher }

    /// <summary>Weapon definition (section 8: cartoon weapons, aim assist, touch tuning).</summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "Sheru/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string id = "fist";
        public string displayName = "Lion Fists";
        public WeaponKind kind = WeaponKind.Melee;

        [Header("Damage")]
        public float damage = 12f;
        public float headshotMultiplier = 1.5f;
        [Range(0f, 1f)] public float critChance;

        [Header("Timing")]
        public float fireInterval = 0.25f;      // melee: swing time
        public int magazineSize = 12;           // melee: -1 = unlimited
        public float reloadSeconds = 1.4f;

        [Header("Ranged")]
        public float range = 25f;
        public float spreadDegrees = 2.5f;
        public int pellets = 1;                 // shotgun > 1
        public bool isProjectile;              // rockets etc.
        public float projectileSpeed = 28f;
        public float projectileRadius = 2.5f;   // explosion radius

        [Header("Feel")]
        public float cameraShake = 0.2f;
        public float hitStopSeconds = 0.05f;
        public Color muzzleColor = new Color(1f, 0.9f, 0.4f);

        private static System.Collections.Generic.Dictionary<string, WeaponData> _defaults;

        /// <summary>Code-defined starter arsenal (zero-asset; section 7/8).</summary>
        public static WeaponData Get(string id)
        {
            _defaults ??= BuildDefaults();
            return _defaults.TryGetValue(id, out var w) ? w : _defaults["fist"];
        }

        private static System.Collections.Generic.Dictionary<string, WeaponData> BuildDefaults()
        {
            var d = new System.Collections.Generic.Dictionary<string, WeaponData>();
            void Add(string id, string name, WeaponKind kind, float dmg, float interval, int mag,
                     float range, bool projectile = false, int pellets = 1, float shake = 0.15f)
            {
                var w = ScriptableObject.CreateInstance<WeaponData>();
                w.id = id; w.displayName = name; w.kind = kind;
                w.damage = dmg; w.fireInterval = interval; w.magazineSize = mag;
                w.range = range; w.isProjectile = projectile; w.pellets = pellets;
                w.cameraShake = shake;
                w.name = $"Weapon_{id}";
                d[id] = w;
            }
            Add("fist", "Lion Fists", WeaponKind.Melee, 10f, 0.32f, -1, 2.2f, shake: 0.1f);
            Add("bat", "Cricket Bat", WeaponKind.Melee, 18f, 0.45f, -1, 2.6f, shake: 0.2f);
            Add("pan", "Iron Tawa", WeaponKind.Melee, 22f, 0.6f, -1, 2.4f, shake: 0.25f);
            Add("claws", "Lion Claws", WeaponKind.Melee, 14f, 0.22f, -1, 2.3f, shake: 0.12f);
            Add("pistol", "Toy Popper", WeaponKind.Pistol, 14f, 0.28f, 14, 30f);
            Add("smg", "Rapid Chatter", WeaponKind.Smg, 9f, 0.09f, 30, 28f, shake: 0.1f);
            Add("shotgun", "Market Blaster", WeaponKind.Shotgun, 8f, 0.9f, 6, 18f, pellets: 6, shake: 0.35f);
            Add("rifle", "Long Stare", WeaponKind.Rifle, 20f, 0.16f, 24, 45f, shake: 0.2f);
            Add("rocket", "Banga Rocket", WeaponKind.Launcher, 60f, 1.6f, 1, 60f, projectile: true, shake: 0.6f);
            Add("grenade", "Chili Bomb", WeaponKind.Throwable, 45f, 1.2f, 3, 20f, projectile: true, shake: 0.4f);
            return d;
        }
    }
}
