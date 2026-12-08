using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Bike physics (section 7): two WheelColliders, automatic lean,
    /// wheelie on hard throttle, speed-sensitive stability assist.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class BikeController : VehicleBase
    {
        [SerializeField] private WheelCollider front, rear;
        [SerializeField] private float motorTorque = 900f;
        [SerializeField] private float maxSteer = 34f;
        [SerializeField] private float leanAngle = 32f;

        private Rigidbody _rb;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 320f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0f); // low CG = fewer tip-overs

            front = MakeWheel(new Vector3(0f, 0.35f, 0.75f));
            rear = MakeWheel(new Vector3(0f, 0.35f, -0.75f));
        }

        private WheelCollider MakeWheel(Vector3 localPos)
        {
            var go = new GameObject("BikeWheel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var wc = go.AddComponent<WheelCollider>();
            wc.radius = 0.34f;
            wc.suspensionDistance = 0.18f;
            var spr = new WheelSuspension { spring = 18000f, damper = 2600f, targetPosition = 0.5f };
            wc.suspensionSpring = spr;

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            vis.transform.localScale = new Vector3(0.68f, 0.1f, 0.68f);
            return wc;
        }

        private void FixedUpdate()
        {
            if (!HasDriver || IsWrecked) return;
            GetDriveInput(out float throttle, out float brake, out float steering);

            float speedKph = _rb.velocity.magnitude * 3.6f;
            float top = data.EffectiveTopSpeed / 3.6f;
            bool nitro = IsNitroActive();

            front.steerAngle = steering * maxSteer * Mathf.Lerp(1f, 0.3f, speedKph / 140f);
            float torque = throttle * motorTorque * (nitro ? 1.6f : 1f);
            if (speedKph > top) torque = 0f;
            rear.motorTorque = torque;
            front.brakeTorque = brake * 900f;
            rear.brakeTorque = brake * 1400f;

            front.GetWorldPose(out var fp, out var fr);
            rear.GetWorldPose(out var rp, out var rr);
            // Visuals are children already; pose sync skipped for placeholder cylinders (they rotate with wheel col).

            // Lean: banking into steer + stability assist at speed.
            Quaternion targetLean = Quaternion.Euler(0f, 0f, -steering * leanAngle * Mathf.Clamp01(speedKph / 40f));
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.Euler(transform.eulerAngles.x, transform.eulerAngles.y, targetLean.eulerAngles.z),
                4f * Time.fixedDeltaTime);

            // Wheelie on full throttle (fun, section 7).
            if (throttle > 0.9f && speedKph < 60f)
                _rb.AddTorque(-transform.right * 180f);
        }
    }
}
