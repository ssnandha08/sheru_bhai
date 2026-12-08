using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>
    /// Melee combo system (section 8): 3-hit light chain → heavy → launcher → finisher,
    /// dodge/counter hooks, anime hit-stop + camera shake. Aim: touch-friendly
    /// auto-facing of the nearest threat inside a forward cone.
    /// </summary>
    public sealed class MeleeSystem : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private Transform attackPoint;
        [SerializeField] private Transform headPoint;

        [Header("Tuning")]
        [SerializeField] private float comboWindow = 0.85f;
        [SerializeField] private float dodgeDistance = 3.2f;
        [SerializeField] private float heavyMultiplier = 1.8f;
        [SerializeField] private float launcherMultiplier = 1.4f;
        [SerializeField] private float finisherMultiplier = 3.2f;
        [SerializeField] private LayerMask hittableMask = ~0;

        private int _comboStep;              // 0 = idle, 1..3 light chain
        private float _nextSwingAt;          // unscaled time gate
        private float _comboExpiresAt;
        private float _lastAttackAt;
        private bool _dodging;

        public int ComboStep => _comboStep;

        private void Awake()
        {
            if (attackPoint == null)
            {
                var p = new GameObject("AttackPoint");
                p.transform.SetParent(transform, false);
                p.transform.localPosition = new Vector3(0f, 1.1f, 0.7f);
                attackPoint = p.transform;
            }
            if (headPoint == null) headPoint = transform;
        }

        /// <summary>Called by WeaponSystem when the equipped weapon is melee (section 8).</summary>
        public void TrySwing(bool heavy)
        {
            if (Time.unscaledTime < _nextSwingAt || _dodging) return;
            Swing(heavy);
        }

        /// <summary>Dodge = Jump while aiming (section 8) — quick forward dash.</summary>
        public void TryDodgeInput()
        {
            if (!_dodging) TryDodge();
        }

        public bool IsDodging => _dodging;

        private void Swing(bool heavy)
        {
            if (Died()) return;

            // Auto-face nearest enemy in cone (aim assist for touch, section 8).
            var enemy = FindConeTarget(60f, 4f);
            Transform target = enemy;
            if (target != null)
            {
                Vector3 flat = target.position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(flat), 0.35f);
            }

            bool finisher = heavy && _comboStep >= 3;
            bool launcher = heavy && _comboStep == 2 && !finisher;

            _nextSwingAt = Time.unscaledTime + (heavy ? 0.55f : 0.32f);
            _comboExpiresAt = Time.unscaledTime + comboWindow;
            _comboStep = finisher || launcher ? 0 : _comboStep + 1;
            _lastAttackAt = Time.unscaledTime;

            float damage = 10f; // base fist; weapon multiplier applied by WeaponSystem when armed
            float mult = 1f;
            if (finisher) mult = finisherMultiplier;
            else if (launcher) mult = launcherMultiplier;
            else if (heavy) mult = heavyMultiplier;

            if (target != null && target.TryGetComponent<Health>(out var health))
            {
                bool crit = Random.value < 0.15f;
                health.TakeDamage(damage * mult * (crit ? 1.5f : 1f),
                    target.position + Vector3.up * 1.2f, byPlayer: true, isCritical: crit);

                if (launcher) target.GetComponent<Rigidbody>()?.AddForce(Vector3.up * 7f + transform.forward * 2f, ForceMode.Impulse);
                if (finisher && health.Dead) HitFx.ComicPopup(target.position + Vector3.up * 1.8f, "K.O.!");
                else HitFx.ComicPopup(target.position + Vector3.up * 1.6f, heavy ? "BAM!" : "POW!");

                // Hit-stop (section 12): freeze 60 ms on impacts.
                HitFx.HitStop(heavy ? 0.07f : 0.045f);
            }

            EventBus.Publish(new CameraShakeEvent { Amount = heavy ? 0.35f : 0.18f });
            Audio.AudioManager.Instance?.PlaySfx(target != null ? "punch" : "whoosh",
                target != null ? target.position : (Vector3?)transform.position);
            // Swing VFX hook (Step 13 adds slash arcs).
            EventBus.Publish(new AbilityTriggeredEvent { AbilityId = "melee_swing", CooldownRemaining = 0f });
        }

        /// <summary>Quick dash away from current facing (section 8 dodge).</summary>
        private void TryDodge()
        {
            var cc = GetComponent<CharacterController>();
            if (cc == null) return;
            _dodging = true;
            Vector3 dir = -transform.forward;
            float step = dodgeDistance / 10f;
            StartCoroutine(DodgeSteps(cc, dir, step, 10));
        }

        private System.Collections.IEnumerator DodgeSteps(CharacterController cc, Vector3 dir, float step, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                cc.Move(dir * step);
                yield return null;
            }
            _dodging = false;
        }

        private bool Died()
        {
            return TryGetComponent<Health>(out var h) && h.Dead;
        }

        /// <summary>Nearest enemy inside cone angle & range, with line of sight (registry-based).</summary>
        public Transform FindConeTarget(float coneDegrees, float range)
        {
            var best = Health.FindNearestEnemy(transform.position + Vector3.up * 1.4f, range,
                transform.forward, coneDegrees);
            if (best == null) return null;
            // Line of sight check
            Vector3 to = best.transform.position + Vector3.up * 1.2f - (transform.position + Vector3.up * 1.4f);
            if (Physics.Raycast(transform.position + Vector3.up * 1.4f, to.normalized, out var hit, range) &&
                (hit.transform == best.transform || hit.transform.IsChildOf(best.transform)))
                return best.transform;
            return null;
        }
    }
}
