using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>
    /// Ranged/melee weapon dispatch (section 8): magazine + reload, hitscan with spread,
    /// aim assist tuned for touch, pooled projectiles for launchers/throwables.
    /// Unlimited ammo in Unlimited-Money mode; Realistic Mode still grants free refills (section 5).
    /// </summary>
    public sealed class WeaponSystem : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private Transform muzzle;
        [SerializeField] private MeleeSystem melee;

        [Header("Aim assist (section 8)")]
        [SerializeField] private float assistConeDegrees = 18f;
        [SerializeField] private float assistSnapDegrees = 7f;

        public WeaponData Current { get; private set; }
        public int AmmoInMag { get; private set; }
        public bool IsReloading { get; private set; }

        private float _nextShotAt;
        private float _reloadEndsAt;
        private MonoPool<Projectile> _projectilePool;

        private void Awake()
        {
            if (melee == null) melee = GetComponent<MeleeSystem>();
            if (muzzle == null)
            {
                var m = new GameObject("Muzzle");
                m.transform.SetParent(transform, false);
                m.transform.localPosition = new Vector3(0.25f, 1.3f, 0.6f);
                muzzle = m.transform;
            }

            // Pooled projectile template (inactive, parented under a hidden root).
            var templateGo = new GameObject("[ProjectileTemplate]");
            templateGo.SetActive(false);
            var template = templateGo.AddComponent<Projectile>();
            _projectilePool = new MonoPool<Projectile>(template, 8, templateGo.transform.parent);

            Equip("fist");
        }

        public void Equip(string weaponId)
        {
            Current = WeaponData.Get(weaponId);
            AmmoInMag = Current.magazineSize < 0 ? -1 : Current.magazineSize;
            IsReloading = false;
        }

        private void Update()
        {
            var input = MergedInput.Current;

            // Dodge first (jump + aim, section 8).
            if (input.Jump && input.Aim) melee?.TryDodgeInput();

            if (Time.unscaledTime < _nextShotAt) return;

            if (IsReloading)
            {
                if (Time.unscaledTime >= _reloadEndsAt) FinishReload();
                return;
            }

            if (input.Attack) Fire(false);
            else if (input.Heavy) Fire(true);
        }

        private void Fire(bool heavy)
        {
            if (Current == null) return;

            if (Current.kind == WeaponKind.Melee)
            {
                // Melee flows through MeleeSystem combos (section 8).
                _nextShotAt = Time.unscaledTime + 0.05f;
                melee?.TrySwing(heavy);
                return;
            }

            if (AmmoInMag == 0) { BeginReload(); return; }

            _nextShotAt = Time.unscaledTime + Current.fireInterval;
            if (AmmoInMag > 0) AmmoInMag--;

            Vector3 origin = muzzle.position;
            Vector3 baseDir = ApplyAimAssist(origin, CameraDirection());

            for (int p = 0; p < Mathf.Max(1, Current.pellets); p++)
            {
                Vector3 dir = ApplySpread(baseDir);
                if (Current.isProjectile) SpawnProjectile(origin, dir);
                else Hitscan(origin, dir);
            }

            EventBus.Publish(new CameraShakeEvent { Amount = Current.cameraShake });
            Audio.AudioManager.Instance?.PlaySfx(Current.isProjectile ? "whoosh" : "punch",
                muzzle.position, 0.12f, 0.7f);
            // Muzzle flash hook (Step 13 VFX).
            if (AmmoInMag == 0 && Current.magazineSize > 0) BeginReload();
        }

        private static Vector3 CameraDirection()
        {
            var cam = Camera.main;
            return cam != null ? cam.transform.forward : Vector3.forward;
        }

        /// <summary>Touch-friendly aim assist: gently bend shots toward the nearest enemy in a cone.</summary>
        private Vector3 ApplyAimAssist(Vector3 origin, Vector3 dir)
        {
            var target = Health.FindNearestEnemy(origin, Current.range, dir, assistConeDegrees);
            if (target == null) return dir;
            Vector3 to = (target.transform.position + Vector3.up * 1.1f) - origin;
            if (Physics.Raycast(origin, to.normalized, out var hit, Current.range) &&
                hit.transform != target.transform && !hit.transform.IsChildOf(target.transform))
                return dir; // blocked
            Vector3 wanted = to.normalized;
            return Vector3.RotateTowards(dir, wanted, assistSnapDegrees * Mathf.Deg2Rad, 0f);
        }

        private Vector3 ApplySpread(Vector3 dir)
        {
            if (Current.spreadDegrees <= 0f) return dir;
            float spread = Current.spreadDegrees;
            return Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f) * dir;
        }

        private void Hitscan(Vector3 origin, Vector3 dir)
        {
            if (!Physics.Raycast(origin, dir, out var hit, Current.range, ~0, QueryTriggerInteraction.Ignore))
                return;

            float damage = Current.damage;
            bool crit = Random.value < Current.critChance;
            if (crit) damage *= Current.headshotMultiplier;

            if (hit.collider.TryGetComponent<Health>(out var h) ||
                (hit.collider.transform.parent != null &&
                 hit.collider.transform.parent.TryGetComponent<Health>(out h)))
            {
                h.TakeDamage(damage, hit.point, byPlayer: true, isCritical: crit);
                if (h.Dead) HitFx.ComicPopup(hit.point + Vector3.up * 0.5f, "POOF!");
            }

            // Impact comic spark (section 12).
            if (Random.value < 0.35f) HitFx.ComicPopup(hit.point, Random.value < 0.5f ? "ZIP!" : "TAK!");
        }

        private void SpawnProjectile(Vector3 origin, Vector3 dir)
        {
            var proj = _projectilePool.Get(origin, Quaternion.LookRotation(dir));
            proj.Launch(this, dir * Current.projectileSpeed, Current);
        }

        /// <summary>Called by Projectile on impact to release back to pool.</summary>
        public void ReleaseProjectile(Projectile p) => _projectilePool?.Release(p);

        private void BeginReload()
        {
            if (Current == null || Current.magazineSize <= 0 || IsReloading) return;
            IsReloading = true;
            _reloadEndsAt = Time.unscaledTime + Current.reloadSeconds;
        }

        private void FinishReload()
        {
            IsReloading = false;
            AmmoInMag = Current.magazineSize;
        }

        /// <summary>Explosion damage with falloff (rockets, grenades) — used by Projectile.</summary>
        public static void Explode(Vector3 center, float radius, float damage, bool byPlayer)
        {
            var hits = Physics.OverlapSphere(center, radius);
            foreach (var h in hits)
            {
                if (h.TryGetComponent<Health>(out var health))
                {
                    float dist = Vector3.Distance(center, h.transform.position);
                    float falloff = Mathf.Clamp01(1f - dist / radius);
                    health.TakeDamage(damage * Mathf.Lerp(0.3f, 1f, falloff), center, byPlayer);
                }
            }
            HitFx.ComicPopup(center + Vector3.up, "BOOM!", 1.6f, new Color(1f, 0.6f, 0.2f));
            HitFx.Shake(0.6f);
            Audio.AudioManager.Instance?.PlaySfx("explosion", center, 0.1f, 1f);
        }
    }
}
