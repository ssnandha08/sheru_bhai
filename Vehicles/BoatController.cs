using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Boat physics (section 7): buoyancy spring at waterline, rudder steering,
    /// throttle, waves bob, subs dive (negative buoyancy when targeted).
    /// Water plane is expected at y = 0 (World system keeps it there).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BoatController : VehicleBase
    {
        [SerializeField] private float buoyancyForce = 22f;
        [SerializeField] private float accelForce = 14f;
        [SerializeField] private float turnTorque = 2.6f;
        [SerializeField] private float dragInWater = 2.4f;

        private Rigidbody _rb;
        private bool _diving;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 2400f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.useGravity = true;
            _diving = data != null && data.maxAltitude < 0f; // submarines
        }

        private void FixedUpdate()
        {
            if (!HasDriver || IsWrecked) return;
            GetDriveInput(out float throttle, out float brake, out float steering);

            float waterY = 0f;
            float depth = waterY - transform.position.y;
            bool submerged = depth > -0.4f;

            if (submerged)
            {
                // Buoyancy: spring stronger the deeper you sit.
                float buoy = _diving ? -buoyancyForce * 0.6f : buoyancyForce * (1f + depth * 1.5f);
                _rb.AddForce(Vector3.up * buoy, ForceMode.Acceleration);

                // Water drag.
                _rb.velocity = Vector3.Lerp(_rb.velocity,
                    Vector3.ProjectOnPlane(_rb.velocity, Vector3.up) * 0.98f, dragInWater * Time.fixedDeltaTime);

                // Bob with a gentle sine (waves).
                _rb.AddForce(Vector3.up * Mathf.Sin(Time.time * 1.7f + transform.position.x * 0.2f) * 0.6f);
            }

            // Propulsion (works in and out of water for arcade fun).
            bool nitro = IsNitroActive();
            float boost = nitro ? 1.7f : 1f;
            _rb.AddForce(transform.forward * (throttle - brake * 0.7f) * accelForce * boost, ForceMode.Acceleration);
            _rb.AddTorque(transform.up * steering * turnTorque * Mathf.Clamp01(_rb.velocity.magnitude / 6f + 0.35f), ForceMode.Acceleration);

            // Sub dive/surface: Move.y intent (joystick held) when diving-capable.
            if (_diving)
            {
                float vertical = throttle; // hold gas to submerge deeper when nose down; simplified: constant dive
                _rb.AddForce(Vector3.down * 6f * Mathf.Abs(vertical), ForceMode.Acceleration);
            }

            // Keep roughly upright.
            Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (flatFwd.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(flatFwd, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, target, 1.8f * Time.fixedDeltaTime));
            }
        }

        private void OnCollisionEnter(Collision c)
        {
            if (!HasDriver) return;
            float impact = c.impulse.magnitude / 1200f;
            if (impact > 1f) ApplyDamage(impact * 6f);
        }
    }
}
