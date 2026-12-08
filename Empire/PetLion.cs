using Sheru.Combat;
using Sheru.Core;
using UnityEngine;

namespace Sheru.Empire
{
    /// <summary>
    /// Pet lion companion "Simba Jr." (section 10): follows the player, attacks
    /// nearby enemies, can be fed/trainable (stats), dresses up (mane accessory
    /// colour), and becomes RIDABLE at max level. Procedural lion placeholder —
    /// real model drops into the root later.
    /// </summary>
    public sealed class PetLion : MonoBehaviour
    {
        public static PetLion Instance { get; private set; }

        public int Level { get; private set; } = 1;
        public int Hunger { get; private set; } = 100;   // 0 = hungry, loses attack speed
        public const int MaxLevel = 10;

        private Transform _player;
        private float _nextAttackAt;
        private float _hungerTick;
        private bool _riding;
        private Transform _visual;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var root = new GameObject("[SimbaJr]");
            DontDestroyOnLoad(root);
            Instance = root.AddComponent<PetLion>();
            Instance.BuildVisual();
        }

        private void BuildVisual()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "LionBody";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.85f, 0.55f);
            SetColor(body, new Color(0.95f, 0.78f, 0.3f));

            var mane = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(mane.GetComponent<Collider>());
            mane.name = "Mane";
            mane.transform.SetParent(transform, false);
            mane.transform.localPosition = new Vector3(0f, 0.75f, 0.55f);
            mane.transform.localScale = Vector3.one * 0.6f;
            SetColor(mane, new Color(0.55f, 0.35f, 0.12f));

            var tail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(tail.GetComponent<Collider>());
            tail.name = "Tail";
            tail.transform.SetParent(transform, false);
            tail.transform.localPosition = new Vector3(0f, 0.65f, -0.75f);
            tail.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            tail.transform.localScale = new Vector3(0.08f, 0.45f, 0.08f);
            SetColor(tail, new Color(0.95f, 0.78f, 0.3f));

            _visual = transform;
        }

        private static void SetColor(GameObject go, Color c)
        {
            if (!go.TryGetComponent<Renderer>(out var r)) return;
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }

        private void Update()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;
            _player = focus;

            // Hunger decay (feed via phone/empire UI later; slow drain anyway).
            _hungerTick += Time.deltaTime;
            if (_hungerTick > 60f) { _hungerTick = 0f; Hunger = Mathf.Max(0, Hunger - 10); }

            if (_riding) { TickRide(); return; }

            // Follow: stay ~2.5 m behind-right of the player.
            Vector3 want = focus.position - focus.forward * 2.5f + focus.right * 1.2f;
            Vector3 to = want - transform.position;
            to.y = 0f;
            float speed = Hunger > 20f ? 7f : 4.5f; // hungry lion is slow
            if (to.magnitude > 0.4f)
            {
                transform.position += to.normalized * Mathf.Min(to.magnitude, speed) * Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(to), 6f * Time.deltaTime);
            }

            // Attack nearby enemies (section 10 pet attacks).
            if (Time.time >= _nextAttackAt)
            {
                var enemy = Health.FindNearestEnemy(transform.position, 4f);
                if (enemy != null)
                {
                    _nextAttackAt = Time.time + (Hunger > 20f ? 1.6f : 3f);
                    enemy.TakeDamage(12f + Level * 4f, enemy.transform.position + Vector3.up, byPlayer: true);
                    HitFx.ComicPopup(enemy.transform.position + Vector3.up * 1.8f, "GRRR!", 1f,
                        new Color(1f, 0.8f, 0.3f));
                }
            }
        }

        private void TickRide()
        {
            if (_player == null) { _riding = false; return; }
            // While riding, the lion carries the focus target forward at boosted speed.
            var rb = _player.GetComponentInParent<Rigidbody>();
            Vector3 move = _player.forward * 11f * Time.deltaTime;
            var cc = _player.GetComponentInParent<CharacterController>();
            if (cc != null && cc.enabled) cc.Move(move);
            else _player.position += move;
        }

        // ------------------------------------------------------------ care API (section 10)

        public void Feed()
        {
            Hunger = 100;
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "Simba Jr. gobbles the treat! 🦁", Duration = 2f });
        }

        public void Train()
        {
            if (Level >= MaxLevel)
            {
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Simba Jr. is MAX level — ride him!", Duration = 2.5f });
                return;
            }
            Level++;
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"Simba Jr. → level {Level}!", Duration = 2f });
        }

        public void Dress(Color maneColor)
        {
            var mane = transform.Find("Mane");
            if (mane != null) SetColor(mane.gameObject, maneColor);
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "Fresh mane drip! ✨", Duration = 1.8f });
        }

        /// <summary>Max level unlock: tap Interact near Simba to ride (section 10).</summary>
        private void LateUpdate()
        {
            if (Level < MaxLevel || _player == null) return;
            if (_riding)
            {
                if (MergedInput.Current.Interact) { _riding = false; _player.SetParent(null); }
                return;
            }
            if (MergedInput.Current.Interact &&
                (transform.position - _player.position).sqrMagnitude < 3f * 3f)
            {
                _riding = true;
                _player.SetParent(transform, true);
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "Riding Simba Jr.! 🦁👑", Duration = 2.5f });
            }
        }
    }
}
