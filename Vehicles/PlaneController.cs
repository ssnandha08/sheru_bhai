using UnityEngine;
using Sheru.Core;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Airplane flight (section 7): runway takeoff & landing, lift curve, stall,
    /// arcade easy mode with auto-stabilize + auto-level, landing gear flag.
    /// Controls: joystick Y = throttle, joystick X = yaw, right drag = pitch/roll.
    /// Aim button = auto-level (easy mode assist).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlaneController : VehicleBase
    {
        [SerializeField] private float thrustForce = 42f;
        [SerializeField] private float liftFactor = 0.16f;      // per (m/s)²
        [SerializeField] private float pitchTorque = 55f;
        [SerializeField] private float rollTorque = 70f;
        [SerializeField] private float yawTorque = 30f;
        [SerializeField] private float groundDrag = 2.2f;
        [SerializeField] private bool gearDown = true;

        private Rigidbody _rb;
        private bool _airborne;
        private float _throttleInput;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 3200f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.drag = 0.35f;
            _rb.angularDrag = 3f;
            _rb.centerOfMass = new Vector3(0f, -0.4f, 0.2f);
        }

        protected override void OnCameraSwitch()
        {
            // CAM button toggles landing gear in flight (section 7).
            gearDown = !gearDown;
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = gearDown ? "GEAR DOWN" : "GEAR UP", Duration = 1.2f });
        }

        private void FixedUpdate()
        {
            if (!HasDriver || IsWrecked) return;

            var i = MergedInput.Current;
            // Throttle: joystick Y or trigger axis, sticky.
            if (Mathf.Abs(i.Move.y) > 0.08f || Mathf.Abs(i.Throttle) > 0.02f)
                _throttleInput = Mathf.Clamp01(Mathf.Max(i.Move.y, i.Throttle));

            float yawInput = i.Move.x;
            float pitchInput = Mathf.Clamp(-i.Look.y * 3f, -1f, 1f); // pull back = climb
            float rollInput = Mathf.Clamp(i.Look.x * 3f, -1f, 1f);

            bool easyMode = data != null && data.autoStabilize;
            bool autoLevel = easyMode || i.Aim; // Aim = manual auto-level assist

            float speed = _rb.velocity.magnitude;
            float speedKph = speed * 3.6f;
            bool onGround = Physics.Raycast(transform.position, Vector3.down, out var gh, 2.6f);

            // --- thrust ---
            float thrust = _throttleInput * thrustForce * (data != null ? 0.7f + data.acceleration * 0.6f : 1f);
            bool nitro = IsNitroActive();
            if (nitro) thrust *= 1.5f;
            _rb.AddForce(transform.forward * thrust);

            // --- lift (with stall) ---
            float stallSpeed = (data != null ? data.takeoffSpeedKph : 90f) / 3.6f;
            if (onGround && speed < stallSpeed * 0.9f)
            {
                _rb.drag = groundDrag; // rolling friction
            }
            else
            {
                _rb.drag = 0.35f;
                float lift = speed * speed * liftFactor;
                if (speed < stallSpeed) lift *= speed / stallSpeed; // soft stall
                _rb.AddForce(Vector3.up * lift);
                _airborne = !onGround || lift > 9.8f;
            }

            // --- torque controls (reduced at high speed for stability) ---
            float authority = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(speedKph / 500f));
            if (!_airborne && speedKph < (data != null ? data.takeoffSpeedKph : 90f) * 0.8f)
            {
                // On runway: only yaw (nose wheel) + gentle pitch.
                _rb.AddTorque(transform.up * yawInput * yawTorque * authority);
                _rb.AddTorque(transform.right * pitchInput * pitchTorque * 0.35f);
            }
            else
            {
                _rb.AddTorque(transform.right * pitchInput * pitchTorque * authority);
                _rb.AddTorque(transform.forward * -rollInput * rollTorque * authority);
                _rb.AddTorque(transform.up * yawInput * yawTorque * authority);

                // Auto-level roll (and gentle pitch) when no roll input.
                if (autoLevel && Mathf.Abs(rollInput) < 0.05f)
                {
                    Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                    float bank = Vector3.SignedAngle(flatRight, transform.right, transform.forward);
                    _rb.AddTorque(transform.forward * bank * 0.9f);
                }
                if (autoLevel && Mathf.Abs(pitchInput) < 0.05f)
                {
                    float climb = Vector3.SignedAngle(
                        Vector3.ProjectOnPlane(transform.forward, Vector3.up), transform.forward, transform.right);
                    _rb.AddTorque(transform.right * -climb * 0.5f);
                }
            }

            // --- takeoff / landing feedback ---
            bool wasAirborne = _airborne;
            _airborne = !onGround;
            if (!wasAirborne && _airborne && speedKph > stallSpeed * 3.6f * 0.9f)
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "WHEELS UP!", Duration = 1.5f });
            if (wasAirborne && _airborne == false && onGround)
            {
                // Landing quality: rate of descent at touchdown.
                float sink = -_rb.velocity.y;
                string msg = sink < 3f ? "SMOOTH LANDING!" : sink < 7f ? "landing..." : "HARD LANDING!";
                EventBus.Publish(new ToastRequestedEvent { MessageKey = msg, Duration = 2f });
                if (sink > 10f) ApplyDamage(25f);
            }

            // Altitude ceiling (section 7 VehicleData.maxAltitude).
            float ceiling = data != null ? Mathf.Max(150f, data.maxAltitude) : 400f;
            if (transform.position.y > ceiling)
            {
                _rb.velocity = new Vector3(_rb.velocity.x, Mathf.Min(_rb.velocity.y, 0f), _rb.velocity.z);
            }

            // Visual gear flag (placeholder — real gear models later).
            if (gearDown != (transform.localScale.y >= 1f)) { /* hook for animator */ }
        }
    }
}
