using Sheru.Data;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>Pooled projectile: rockets/grenades/chili bombs with explosion falloff (section 8).</summary>
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private float lifeSeconds = 6f;

        private WeaponSystem _owner;
        private Vector3 _velocity;
        private WeaponData _weapon;
        private float _dieAt;
        private bool _launched;

        public void Launch(WeaponSystem owner, Vector3 velocity, WeaponData weapon)
        {
            _owner = owner;
            _velocity = velocity;
            _weapon = weapon;
            _dieAt = Time.time + lifeSeconds;
            _launched = true;
        }

        private void Update()
        {
            if (!_launched) return;

            // Simple ballistic arc for grenades (projectiles arc), straight for rockets.
            if (_weapon != null && _weapon.kind == WeaponKind.Throwable)
                _velocity += Physics.gravity * Time.deltaTime;

            float step = _velocity.magnitude * Time.deltaTime;
            if (Physics.Raycast(transform.position, _velocity.normalized, out var hit, step + 0.15f,
                    ~0, QueryTriggerInteraction.Ignore))
            {
                Detonate(hit.point);
                return;
            }

            transform.position += _velocity.normalized * step;
            transform.rotation = Quaternion.LookRotation(_velocity);

            if (Time.time >= _dieAt) Detonate(transform.position);
        }

        private void Detonate(Vector3 point)
        {
            _launched = false;
            if (_weapon != null)
                WeaponSystem.Explode(point, _weapon.projectileRadius, _weapon.damage, byPlayer: true);
            _owner?.ReleaseProjectile(this);
        }
    }
}
