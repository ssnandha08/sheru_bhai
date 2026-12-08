using Sheru.Core;
using UnityEngine;

namespace Sheru.Wanted
{
    /// <summary>
    /// Foot police officer behaviour (section 9): chases via its EnemyAI, but instead
    /// of beating the player down it attempts a non-lethal ARREST when close for
    /// ~1.6 s (WantedSystem handles the BUSTED outcome). Knocked out = poof, no gore.
    /// </summary>
    public sealed class PoliceUnit : MonoBehaviour
    {
        [SerializeField] private float arrestRange = 2.2f;
        [SerializeField] private float arrestSeconds = 1.6f;

        private float _inRangeSince = -1f;
        private float _warnAt;

        private void Update()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;
            if (WantedSystem.Instance == null || WantedSystem.Instance.Stars == 0)
            {
                _inRangeSince = -1f;
                return;
            }

            float d = Vector3.Distance(transform.position, focus.position);
            if (d <= arrestRange)
            {
                if (_inRangeSince < 0f) _inRangeSince = Time.time;

                // Comic warning before the grab (section 12 feel).
                if (Time.time - _inRangeSince > 0.4f && Time.time > _warnAt)
                {
                    _warnAt = Time.time + 2f;
                    Combat.HitFx.ComicPopup(transform.position + Vector3.up * 2.4f, "STOP! 🚔", 0.9f,
                        new Color(0.55f, 0.75f, 1f));
                }
            }
            else _inRangeSince = -1f;
            // Actual BUSTED evaluation lives in WantedSystem (central, distance-based).
        }

        /// <summary>Used by WantedSystem's arrest radius check.</summary>
        public bool TryArrestProgress(float dt)
        {
            _inRangeSince += dt;
            return _inRangeSince >= arrestSeconds;
        }
    }

    /// <summary>
    /// Police cruiser pursuit (section 9): steers toward the player at speed,
    /// flashes siren lights, rams lightly (damage to player's vehicle), blocks roads.
    /// </summary>
    public sealed class PoliceCarAI : MonoBehaviour
    {
        private const float Speed = 17f;
        private Light _sirenA, _sirenB;
        private float _flash;
        private Transform _target;

        private void Start()
        {
            // Siren lights (red/blue alternating — anime style, no audio yet).
            _sirenA = MakeSiren(new Color(1f, 0.2f, 0.2f), new Vector3(-0.5f, 1.6f, 0f));
            _sirenB = MakeSiren(new Color(0.25f, 0.45f, 1f), new Vector3(0.5f, 1.6f, 0f));
        }

        private Light MakeSiren(Color c, Vector3 localPos)
        {
            var go = new GameObject("Siren");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = 12f;
            l.intensity = 0f;
            return l;
        }

        private void Update()
        {
            var focus = FocusTarget.Current;
            if (focus == null) { return; }
            _target = focus;

            // Siren flash.
            _flash += Time.deltaTime;
            bool phase = Mathf.FloorToInt(_flash * 4f) % 2 == 0;
            if (_sirenA != null) _sirenA.intensity = phase ? 2.4f : 0f;
            if (_sirenB != null) _sirenB.intensity = phase ? 0f : 2.4f;

            // Steer toward player (kinematic chase — cheap & reliable on mobile).
            Vector3 to = focus.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.5f) return;

            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(to), 2.2f * Time.deltaTime);
            transform.position += transform.forward * (Speed * Time.deltaTime);

            // Keep on ground.
            if (Physics.Raycast(transform.position + Vector3.up * 3f, Vector3.down, out var hit, 10f))
                transform.position = new Vector3(transform.position.x, hit.point.y + 0.9f, transform.position.z);

            // Ram: damage the player's vehicle on contact.
            if (to.magnitude < 3.2f)
            {
                var veh = focus.GetComponentInParent<Vehicles.VehicleBase>();
                if (veh != null) veh.ApplyDamage(12f * Time.deltaTime * 10f);
            }
        }
    }

    /// <summary>Police helicopter from 4★+ (section 9): circles, spotlight, radio taunts.</summary>
    public sealed class PoliceHeliAI : MonoBehaviour
    {
        private Transform _spot;
        private float _tauntAt;

        private void Start()
        {
            var s = new GameObject("Spotlight");
            s.transform.SetParent(transform, false);
            s.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _spot = s.transform;
            var l = s.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 35f;
            l.range = 80f;
            l.intensity = 2.2f;
            l.color = new Color(1f, 0.95f, 0.8f);
        }

        private void Update()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;

            // Orbit above the player.
            Vector3 center = focus.position + Vector3.up * 55f;
            Vector3 offset = new Vector3(Mathf.Cos(Time.time * 0.5f), 0f, Mathf.Sin(Time.time * 0.5f)) * 35f;
            Vector3 want = center + offset;
            transform.position = Vector3.Lerp(transform.position, want, 1.2f * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(focus.position - transform.position);

            if (_spot != null)
            {
                _spot.rotation = Quaternion.LookRotation(focus.position - _spot.position);
                if (Time.time > _tauntAt)
                {
                    _tauntAt = Time.time + 6f;
                    Combat.HitFx.ComicPopup(transform.position + Vector3.up * 3f,
                        "SURRENDER, SHERU!", 1.1f, new Color(0.7f, 0.85f, 1f));
                }
            }
        }
    }
}
