using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Combat
{
    /// <summary>
    /// Health for player, NPCs and enemies (section 8). Anime-style outcomes only:
    /// enemies "poof" away or get knocked out — no blood, no gore (section 1/19).
    /// Child-Safe Mode further softens outcomes (enemies always just poof).
    /// </summary>
    public sealed class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool isPlayer;
        [SerializeField] private string entityId = "";       // enemy archetype id or avatar id
        [SerializeField] private float stunTimer;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool Dead { get; private set; }
        public bool IsPlayer => isPlayer;
        public bool IsStunned => stunTimer > 0f;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;

        /// <summary>Live registry — avoids FindObjectsOfType scans in hot paths (section 15).</summary>
        public static readonly System.Collections.Generic.List<Health> All =
            new System.Collections.Generic.List<Health>(128);

        public static Health PlayerInstance { get; private set; }

        private void OnEnable()
        {
            All.Add(this);
            if (isPlayer) PlayerInstance = this;
        }

        private void OnDisable()
        {
            All.Remove(this);
            if (PlayerInstance == this) PlayerInstance = null;
        }

        /// <summary>Nearest living non-player Health (used by AI targeting and aim assist).</summary>
        public static Health FindNearestEnemy(Vector3 from, float maxRange, Vector3? fromDir = null, float coneDeg = 180f)
        {
            Health best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                var h = All[i];
                if (h == null || h.IsPlayer || h.Dead) continue;
                Vector3 to = h.transform.position - from;
                float dist = to.magnitude;
                if (dist > maxRange) continue;
                if (fromDir.HasValue)
                {
                    float angle = Vector3.Angle(fromDir.Value, to);
                    if (angle > coneDeg * 0.5f && dist > 2f) continue;
                }
                float score = dist;
                if (score < bestScore) { bestScore = score; best = h; }
            }
            return best;
        }

        private void Awake()
        {
            Current = maxHealth;
            if (string.IsNullOrEmpty(entityId)) entityId = gameObject.name;
        }

        private void Update()
        {
            if (stunTimer > 0f) stunTimer -= Time.deltaTime;
        }

        /// <summary>Wires an EnemyData archetype at spawn time.</summary>
        public void Configure(string id, float max, bool player, EnemyData _ = null)
        {
            entityId = id;
            maxHealth = max;
            Current = max;
            isPlayer = player;
            Dead = false;
        }

        public void ApplyStun(float seconds)
        {
            if (Dead) return;
            stunTimer = Mathf.Max(stunTimer, seconds);
            if (!isPlayer)
                EventBus.Publish(new EnemyStunnedEvent { EnemyId = entityId, Duration = seconds });
        }

        /// <summary>Central damage entry. Returns true if the hit landed (not blocked/dead).</summary>
        public bool TakeDamage(float amount, Vector3 hitPosition, bool byPlayer, bool isCritical = false)
        {
            if (Dead || amount <= 0f) return false;

            Current = Mathf.Max(0f, Current - amount);

            EventBus.Publish(new MeleeHitEvent
            {
                Damage = Mathf.RoundToInt(amount),
                Position = hitPosition,
                IsCritical = isCritical,
                TargetIsPlayer = isPlayer
            });

            if (isPlayer)
                EventBus.Publish(new PlayerHealthChangedEvent { Current = Current, Max = maxHealth });

            if (Current <= 0f) Die(byPlayer, hitPosition);
            return true;
        }

        public void Heal(float amount)
        {
            if (Dead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            if (isPlayer)
                EventBus.Publish(new PlayerHealthChangedEvent { Current = Current, Max = maxHealth });
        }

        private void Die(bool byPlayer, Vector3 position)
        {
            Dead = true;
            stunTimer = 0f;

            if (isPlayer)
            {
                EventBus.Publish(new PlayerDiedEvent { });
                return;
            }

            // Anime outcome: poof away (section 1). Child-safe mode: always poof, gentler.
            EventBus.Publish(new EnemyDiedEvent
            {
                EnemyId = entityId,
                Archetype = entityId,
                Position = position,
                ByPlayer = byPlayer
            });

            StartCoroutine(PoofAndDespawn());
        }

        private System.Collections.IEnumerator PoofAndDespawn()
        {
            // Brief shrink + spin = "poof" (no particles required; VFX system adds flair in Step 13).
            var t = transform;
            Vector3 start = t.localScale;
            float dur = 0.35f;
            for (float k = 0f; k < dur; k += Time.deltaTime)
            {
                float u = k / dur;
                t.localScale = Vector3.Lerp(start, Vector3.zero, u);
                t.Rotate(0f, 720f * Time.deltaTime, 0f);
                yield return null;
            }
            t.localScale = start;
            gameObject.SetActive(false);

            // Missions/progression listen for EnemyDiedEvent; despawn is instant on mobile.
            yield return null;
        }

        public void ReviveFull()
        {
            Dead = false;
            Current = maxHealth;
            transform.localScale = Vector3.one;
            if (isPlayer)
                EventBus.Publish(new PlayerHealthChangedEvent { Current = Current, Max = maxHealth });
        }
    }
}
