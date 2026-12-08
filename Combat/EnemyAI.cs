using Sheru.Core;
using Sheru.Data;
using UnityEngine;
using UnityEngine.AI;

namespace Sheru.Combat
{
    public enum EnemyState { Idle, Patrol, Chase, AttackRanged, AttackMelee, TakeCover, Stunned, Flee, Dead }

    /// <summary>
    /// Enemy AI (section 8): NavMesh movement with steering fallback, cover points,
    /// group aggro, multi-phase bosses, stun reactions. Behaviour = cheap state machine
    /// (mobile-first; full behaviour trees only where needed later).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class EnemyAI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private EnemyData data;

        [Header("Vision")]
        [SerializeField] private float sightRange = 22f;
        [SerializeField] private float loseInterestAfter = 6f;

        public EnemyState State { get; private set; } = EnemyState.Idle;

        private Health _health;
        private NavMeshAgent _agent;
        private Transform _target;
        private float _nextAttackAt;
        private float _lastSawTargetAt;
        private float _phaseSpeedMul = 1f;
        private float _phaseDamageMul = 1f;
        private int _phase;
        private Vector3 _home;
        private bool _hasNavMesh;

        private static readonly Color[] ArchetypeColors =
        {
            new Color(0.6f, 0.6f, 0.65f),  // Grunt
            new Color(0.8f, 0.4f, 0.35f),  // Brawler
            new Color(0.5f, 0.6f, 0.85f),  // Sniper
            new Color(0.75f, 0.65f, 0.4f), // Driver
            new Color(0.45f, 0.5f, 0.55f), // Riot
            new Color(0.35f, 0.2f, 0.4f),  // Boss
        };

        public void Configure(EnemyData enemyData)
        {
            data = enemyData;
            _health = GetComponent<Health>();
            _health.Configure(data.id, data.maxHealth, player: false, data);
            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.speed = data.moveSpeed;
            _agent.stoppingDistance = data.attackRange * 0.85f;
            _hasNavMesh = _agent.isOnNavMesh;
            _home = transform.position;

            // Visual: colour-code archetype on the body renderer.
            var body = transform.Find("Body");
            if (body != null && body.TryGetComponent<Renderer>(out var r))
            {
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                Color c = ArchetypeColors[(int)Mathf.Clamp((int)data.archetype, 0, ArchetypeColors.Length - 1)];
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                r.SetPropertyBlock(mpb);
            }

            EventBus.Subscribe<AreaAbilityEvent>(OnAreaAbility);
        }

        private void OnDestroy() => EventBus.Unsubscribe<AreaAbilityEvent>(OnAreaAbility);

        private void OnAreaAbility(AreaAbilityEvent e)
        {
            if (_health == null || _health.Dead) return;
            if (Vector3.Distance(transform.position, e.Position) > e.Radius) return;

            // Stun chance reduced by stun resistance; bosses shrug off more (section 8).
            float resist = data != null ? data.stunResistance : 0f;
            float duration = e.Duration * (1f - Mathf.Clamp01(resist));
            if (duration > 0.1f)
            {
                _health.ApplyStun(duration);
                SetState(EnemyState.Stunned);
            }
        }

        private void Update()
        {
            if (_health == null || _health.Dead)
            {
                if (State != EnemyState.Dead) SetState(EnemyState.Dead);
                return;
            }

            if (_health.IsStunned)
            {
                StopAgent();
                SetState(EnemyState.Stunned);
                return;
            }

            AcquireTarget();
            UpdatePhase();

            switch (State)
            {
                case EnemyState.Idle:
                case EnemyState.Patrol:
                    TickIdlePatrol();
                    break;
                case EnemyState.Chase:
                    TickChase();
                    break;
                case EnemyState.AttackMelee:
                    TickAttackMelee();
                    break;
                case EnemyState.AttackRanged:
                    TickAttackRanged();
                    break;
                case EnemyState.TakeCover:
                    TickTakeCover();
                    break;
                case EnemyState.Flee:
                    TickFlee();
                    break;
                case EnemyState.Stunned:
                    StopAgent();
                    if (!_health.IsStunned) SetState(EnemyState.Chase);
                    break;
            }
        }

        // ------------------------------------------------------------ targeting

        private void AcquireTarget()
        {
            var player = Health.PlayerInstance;
            if (player == null || player.Dead) { _target = null; return; }

            float dist = Vector3.Distance(transform.position, player.transform.position);
            bool canSee = dist <= sightRange && HasLineOfSight(player.transform);

            if (canSee)
            {
                _target = player.transform;
                _lastSawTargetAt = Time.time;
                if (State == EnemyState.Idle || State == EnemyState.Patrol)
                    SetState(data.ranged ? EnemyState.Chase : EnemyState.Chase);
            }
            else if (_target != null && Time.time - _lastSawTargetAt > loseInterestAfter)
            {
                _target = null;
                SetState(EnemyState.Patrol);
            }
        }

        private bool HasLineOfSight(Transform target)
        {
            Vector3 from = transform.position + Vector3.up * 1.5f;
            Vector3 to = target.position + Vector3.up * 1.2f;
            return !Physics.Raycast(from, (to - from).normalized, (to - from).magnitude, ~0,
                QueryTriggerInteraction.Ignore);
        }

        private void UpdatePhase()
        {
            if (data == null || !data.isBoss || data.phaseThresholds == null) return;
            float frac = _health.Normalized;
            int newPhase = _phase;
            for (int i = 0; i < data.phaseThresholds.Length; i++)
                if (frac <= data.phaseThresholds[i]) newPhase = Mathf.Max(newPhase, i + 1);

            if (newPhase <= _phase) return;
            _phase = newPhase;
            _phaseSpeedMul = 1f + data.phaseSpeedBonus * _phase;
            _phaseDamageMul = 1f + data.phaseDamageBonus * _phase;
            if (_agent != null) _agent.speed = data.moveSpeed * _phaseSpeedMul;
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "BOSS_PHASE", Duration = 2f });
            HitFx.ComicPopup(transform.position + Vector3.up * 2.4f, $"PHASE {_phase + 1}!", 1.4f, new Color(1f, 0.3f, 0.3f));
        }

        // ------------------------------------------------------------ states

        private void TickIdlePatrol()
        {
            // Wander near home.
            if (_agent != null && _hasNavMesh && !_agent.pathPending && _agent.remainingDistance < 0.6f)
            {
                Vector3 wander = _home + Random.insideUnitSphere * 8f;
                wander.y = _home.y;
                if (NavMesh.SamplePosition(wander, out var hit, 4f, NavMesh.AllAreas))
                    _agent.SetDestination(hit.position);
            }
            MoveAgent();
        }

        private void TickChase()
        {
            if (_target == null) { SetState(EnemyState.Patrol); return; }

            float dist = Vector3.Distance(transform.position, _target.position);

            if (data.ranged && dist <= data.fireRange)
            {
                SetState(EnemyState.AttackRanged);
                return;
            }
            if (!data.ranged && dist <= data.attackRange)
            {
                SetState(EnemyState.AttackMelee);
                return;
            }

            // Low health grunts flee (section 8 behaviour).
            if (_health.Normalized < 0.2f && data.archetype == EnemyArchetype.Grunt)
            {
                SetState(EnemyState.Flee);
                return;
            }

            // Half of ranged enemies duck to cover when hurt.
            if (data.ranged && _health.Normalized < 0.5f && Random.value < 0.01f)
            {
                SetState(EnemyState.TakeCover);
                return;
            }

            SetDestination(_target.position);
            MoveAgent();
            FaceTarget();
        }

        private void TickAttackMelee()
        {
            if (_target == null) { SetState(EnemyState.Patrol); return; }
            FaceTarget();

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > data.attackRange * 1.3f) { SetState(EnemyState.Chase); return; }

            if (Time.time >= _nextAttackAt && HasLineOfSight(_target))
            {
                _nextAttackAt = Time.time + data.attackCooldown;
                if (_target.TryGetComponent<Health>(out var ph))
                    ph.TakeDamage(data.damage * _phaseDamageMul, _target.position + Vector3.up, byPlayer: false);
                EventBus.Publish(new CameraShakeEvent { Amount = 0.15f });
            }
        }

        private void TickAttackRanged()
        {
            if (_target == null) { SetState(EnemyState.Patrol); return; }
            FaceTarget();

            float dist = Vector3.Distance(transform.position, _target.position);
            if (dist > data.fireRange * 1.2f) { SetState(EnemyState.Chase); return; }

            if (Time.time >= _nextAttackAt && HasLineOfSight(_target))
            {
                _nextAttackAt = Time.time + data.attackCooldown;
                // Arcade tracer: instant hitscan (projectile visuals in Step 13).
                if (_target.TryGetComponent<Health>(out var ph))
                    ph.TakeDamage(data.damage * _phaseDamageMul, _target.position + Vector3.up, byPlayer: false);
                HitFx.ComicPopup(transform.position + Vector3.up * 2f, "PIKI!", 0.7f, new Color(0.7f, 0.85f, 1f));
            }
        }

        private void TickTakeCover()
        {
            // Find a point behind cover relative to the player, wait, then re-engage.
            if (_target != null)
            {
                Vector3 away = (transform.position - _target.position).normalized;
                Vector3 spot = transform.position + away * 6f;
                if (NavMesh.SamplePosition(spot, out var hit, 3f, NavMesh.AllAreas))
                    SetDestination(hit.position);
            }
            MoveAgent();
            if (Time.time - _lastSawTargetAt > 3f) SetState(EnemyState.Chase);
        }

        private void TickFlee()
        {
            if (_target == null) { SetState(EnemyState.Idle); return; }
            Vector3 away = (transform.position - _target.position).normalized * 15f;
            Vector3 spot = _home + away;
            if (NavMesh.SamplePosition(spot, out var hit, 8f, NavMesh.AllAreas))
                SetDestination(hit.position);
            MoveAgent();

            // Escape success → despawn quietly.
            if (Vector3.Distance(transform.position, _target.position) > sightRange * 1.3f)
            {
                gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ helpers

        private void SetState(EnemyState s)
        {
            if (State == s) return;
            State = s;

            if (s == EnemyState.TakeCover || s == EnemyState.Flee || s == EnemyState.Idle || s == EnemyState.Patrol)
                return;
        }

        private void SetDestination(Vector3 dest)
        {
            if (_agent != null && _hasNavMesh && _agent.enabled)
                _agent.SetDestination(dest);
            else
            {
                // Steering fallback when no NavMesh is baked (dev scenes).
                Vector3 to = dest - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.25f)
                    transform.position += to.normalized * (data.moveSpeed * _phaseSpeedMul * Time.deltaTime);
            }
        }

        private void MoveAgent()
        {
            if (_agent != null && _hasNavMesh && _agent.enabled && !_agent.pathPending)
            {
                // Sync _hasNavMesh in case a NavMesh was baked after spawn.
                _hasNavMesh = _agent.isOnNavMesh;
            }
        }

        private void StopAgent()
        {
            if (_agent != null && _agent.isOnNavMesh) _agent.ResetPath();
        }

        private void FaceTarget()
        {
            if (_target == null) return;
            Vector3 to = _target.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(to), 8f * Time.deltaTime);
        }
    }
}
