using UnityEngine;
using Sheru.Core;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Helicopter flight (section 7): left joystick = throttle/collective + yaw,
    /// right drag area = pitch/roll. Arcade model: rotor lift, tilt-to-fly,
    /// auto-stabilize option, ground idle when collective is low.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HeliController : VehicleBase
    {
        [SerializeField] private float liftAccel = 22f;
        [SerializeField] private float maxAscent = 14f;
        [SerializeField] private float yawTorque = 90f;
        [SerializeField] private float tiltAngle = 28f;
        [SerializeField] private float forwardSpeed = 26f;
        [SerializeField] private float sideSpeed = 14f;

        private Rigidbody _rb;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1800f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.drag = 0.9f;
            _rb.angularDrag = 2.5f;
        }

        private void FixedUpdate()
        {
            if (!HasDriver || IsWrecked) return;

            var i = MergedInput.Current;
            // Joystick: Y = collective (climb/descend), X = yaw.
            float collective = i.Move.y;
            float yaw = i.Move.x;
            // Right drag / right stick: pitch (y) + roll (x).
            float pitch = Mathf.Clamp(i.Look.y * 2.5f, -1f, 1f);
            float roll = Mathf.Clamp(i.Look.x * 2.5f, -1f, 1f);

            bool nitro = IsNitroActive();

            // Vertical lift.
            float lift = collective > 0.05f ? collective * liftAccel * (nitro ? 1.4f : 1f)
                        : collective < -0.05f ? collective * liftAccel * 0.7f
                        : -6f; // idle sink
            if (_rb.velocity.y < maxAscent || collective < 0f)
                _rb.AddForce(Vector3.up * lift, ForceMode.Acceleration);

            // Yaw.
            _rb.AddTorque(Vector3.up * yaw * yawTorque * Mathf.Deg2Rad * 40f);

            // Tilt to fly: desired forward = rotated by pitch/roll, velocity follows.
            Quaternion tilt = Quaternion.Euler(pitch * tiltAngle, 0f, -roll * tiltAngle);
            Vector3 wantedDir = transform.rotation * tilt * Vector3.forward;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(collective) + 0.35f);
            Vector3 wantedVel = wantedDir * forwardSpeed * speedFactor
                              + (Quaternion.Euler(pitch * tiltAngle, 0f, -roll * tiltAngle) * transform.right) * sideSpeed * Mathf.Abs(roll) * 0.4f;
            wantedVel.y = _rb.velocity.y; // vertical handled by lift
            _rb.velocity = Vector3.Lerp(_rb.velocity, wantedVel, 2.2f * Time.fixedDeltaTime);

            // Visual tilt (cosmetic).
            Quaternion visual = Quaternion.Euler(pitch * tiltAngle * 0.8f, transform.eulerAngles.y, -roll * tiltAngle * 0.8f);
            _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, visual, 5f * Time.fixedDeltaTime));

            // Ground contact: rest when low & descending.
            if (Physics.Raycast(transform.position, Vector3.down, out var hit, 2.2f) &&
                _rb.velocity.y < 0.5f && collective < 0.1f)
            {
                _rb.velocity = new Vector3(_rb.velocity.x * 0.9f, Mathf.Min(_rb.velocity.y, 0f), _rb.velocity.z * 0.9f);
            }
        }
    }
}
