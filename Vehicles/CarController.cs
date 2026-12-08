using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Arcade-realistic mobile car physics (section 7): WheelColliders, drift/handbrake,
    /// nitro, jump-friendly air control with flip scoring, hover mode for flying cars,
    /// visual-only damage smoke hook.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarController : VehicleBase
    {
        [Header("Wheel setup (auto-created)")]
        [SerializeField] private WheelCollider[] wheels = new WheelCollider[4];
        [SerializeField] private Transform[] wheelVisuals = new Transform[4];

        [Header("Tuning")]
        [SerializeField] private float motorTorque = 1400f;
        [SerializeField] private float brakeTorque = 2600f;
        [SerializeField] private float maxSteerAngle = 32f;
        [SerializeField] private float downforce = 55f;
        [SerializeField] private float nitroBoostMultiplier = 1.65f;
        [SerializeField] private float hoverHeight = 1.4f;
        [SerializeField] private float hoverForce = 34f;

        private Rigidbody _rb;
        private bool _grounded;
        private float _airTime;
        private float _accumYaw, _accumPitch, _accumRoll;
        private Vector3 _lastUp;
        private bool _hover;

        protected override void Awake()
        {
            base.Awake();
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.mass = 1300f;
            _hover = data != null && data.hoverMode;
            BuildWheels();
        }

        private void BuildWheels()
        {
            // Runtime wheel colliders: no prefab needed; visuals are placeholder cylinders.
            Vector3[] offs =
            {
                new Vector3(-0.85f, 0.35f, 1.35f), new Vector3(0.85f, 0.35f, 1.35f),
                new Vector3(-0.85f, 0.35f, -1.35f), new Vector3(0.85f, 0.35f, -1.35f)
            };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject($"Wheel_{i}");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = offs[i];
                var wc = go.AddComponent<WheelCollider>();
                wc.radius = 0.36f;
                wc.suspensionDistance = 0.22f;
                var spr = new WheelSuspension();
                spr.spring = 32000f;
                spr.damper = 4200f;
                spr.targetPosition = 0.45f;
                wc.suspensionSpring = spr;
                wc.forceAppPointDistance = 0.25f;
                wheels[i] = wc;

                var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(vis.GetComponent<Collider>());
                vis.name = "Visual";
                vis.transform.SetParent(go.transform, false);
                vis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                vis.transform.localScale = new Vector3(0.72f, 0.12f, 0.72f);
                wheelVisuals[i] = vis.transform;
            }
        }

        protected override void Update()
        {
            base.Update();
            if (HasDriver && !_hover) TrackAirTime();
        }

        private void FixedUpdate()
        {
            if (!HasDriver || IsWrecked) return;

            GetDriveInput(out float throttle, out float brake, out float steering);

            if (_hover) { HoverDrive(throttle, brake, steering); return; }

            float speedKph = _rb.velocity.magnitude * 3.6f;
            float topSpeed = data.EffectiveTopSpeed / 3.6f;
            bool nitro = IsNitroActive();

            // Downforce for grip at speed (section 7 feel).
            _rb.AddForce(-transform.up * downforce * speedKph * 0.01f);

            bool anyWheelGrounded = false;
            for (int i = 0; i < 4; i++)
            {
                if (wheels[i] == null) continue;
                anyWheelGrounded |= wheels[i].isGrounded;

                // Steer: front wheels only, speed-sensitive.
                float steer = i < 2 ? steering * maxSteerAngle * Mathf.Lerp(1f, 0.35f, speedKph / 160f) : 0f;
                wheels[i].steerAngle = steer;

                // Motor: rear-biased AWD.
                float motor = (i >= 2 ? 1f : 0.35f) * throttle * motorTorque *
                              (data != null ? 0.7f + data.acceleration * 0.6f : 1f);
                if (speedKph > topSpeed) motor = 0f;
                if (nitro) motor *= nitroBoostMultiplier;
                wheels[i].motorTorque = motor;

                // Brakes: strong on handbrake rear (drift), balanced otherwise.
                bool hand = MergedInput.Current.Handbrake;
                float b = brake * brakeTorque;
                if (hand && i >= 2) b = brakeTorque * 1.4f;
                wheels[i].brakeTorque = b;

                // Drift: handbrake cuts rear lateral stiffness (section 7 drift mode).
                var fwd = wheels[i].forwardFriction;
                var side = wheels[i].sidewaysFriction;
                bool drift = hand && i >= 2;
                side.stiffness = drift ? 0.55f : (data != null ? 0.9f + data.handling * 0.5f : 1.2f);
                fwd.stiffness = drift ? 0.85f : 1.15f;
                wheels[i].sidewaysFriction = side;
                wheels[i].forwardFriction = fwd;

                SyncVisual(i);
            }

            _grounded = anyWheelGrounded;

            // Air control for stunts (section 7: flips with score).
            if (!_grounded)
            {
                float pitch = (throttle - brake) * 160f * Time.fixedDeltaTime;
                float roll = steering * 140f * Time.fixedDeltaTime;
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(pitch, 0f, roll));
            }
        }

        private void SyncVisual(int i)
        {
            if (wheels[i] == null || wheelVisuals[i] == null) return;
            wheels[i].GetWorldPose(out var pos, out var rot);
            wheelVisuals[i].SetPositionAndRotation(pos, rot);
        }

        private void HoverDrive(float throttle, float brake, float steering)
        {
            // Hover car (section 7): raycast levitation + direct force steering.
            float hover = hoverHeight;
            if (Physics.Raycast(transform.position, Vector3.down, out var hit, hoverHeight * 2f))
                hover = hit.distance;

            float hFactor = Mathf.Clamp01(1f - hover / (hoverHeight * 2f));
            _rb.AddForce(Vector3.up * hoverForce * (0.6f + hFactor), ForceMode.Acceleration);

            bool nitro = IsNitroActive();
            float boost = nitro ? nitroBoostMultiplier : 1f;
            _rb.AddForce(transform.forward * (throttle - brake) * 26f * boost, ForceMode.Acceleration);
            _rb.AddTorque(transform.up * steering * 3.2f, ForceMode.Acceleration);

            // Level out.
            Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            if (flatFwd.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(flatFwd, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, target, 2.5f * Time.fixedDeltaTime));
            }

            // Hover height follow.
            _rb.velocity = new Vector3(_rb.velocity.x, Mathf.Lerp(_rb.velocity.y, (hover - hoverHeight) * 2f, 5f * Time.fixedDeltaTime), _rb.velocity.z);
        }

        // ------------------------------------------------------------ stunts (section 7)

        private void TrackAirTime()
        {
            if (_grounded)
            {
                if (_airTime > 0.55f) ReportStunts();
                _airTime = 0f;
                _accumYaw = _accumPitch = _accumRoll = 0f;
                _lastUp = transform.up;
                return;
            }

            _airTime += Time.deltaTime;
            // Integrate rotation deltas per axis.
            Quaternion delta = Quaternion.Inverse(_lastUp == Vector3.zero ? transform.rotation : Quaternion.LookRotation(transform.forward, _lastUp)) * transform.rotation;
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (axis.x > 0.5f) _accumPitch += angle;
            else if (axis.z > 0.5f) _accumRoll += angle;
            else if (axis.y > 0.5f) _accumYaw += angle;
            _lastUp = transform.up;
        }

        private void ReportStunts()
        {
            int flips = Mathf.FloorToInt(Mathf.Abs(_accumPitch) / 300f) +
                        Mathf.FloorToInt(Mathf.Abs(_accumRoll) / 300f);
            int spins = Mathf.FloorToInt(Mathf.Abs(_accumYaw) / 300f);
            int points = 0;
            if (flips > 0) { points += flips * 500; EventBus.Publish(new StuntScoreEvent { StuntType = "flip", Points = flips * 500 }); }
            if (spins > 0) { points += spins * 250; EventBus.Publish(new StuntScoreEvent { StuntType = "spin", Points = spins * 250 }); }
            if (_airTime > 1.2f) { points += 300; EventBus.Publish(new StuntScoreEvent { StuntType = "jump", Points = 300 }); }
            if (points > 0)
            {
                HitFxStub(points);
                EventBus.Publish(new ToastRequestedEvent { MessageKey = $"STUNT +{points}", Duration = 1.6f });
            }
        }

        private static void HitFxStub(int points)
        {
            // Comic popup above camera focus (HitFx lives in Combat; decoupled via toast above).
        }

        private void OnCollisionEnter(Collision c)
        {
            if (!HasDriver) return;
            float impact = c.impulse.magnitude / 1000f;
            if (impact > 1.2f)
            {
                ApplyDamage(impact * 8f);
                EventBus.Publish(new CameraShakeEvent { Amount = Mathf.Clamp(impact * 0.25f, 0.1f, 0.8f) });
                if (impact > 3f && ServiceLocator.TryGet<ISettingsService>(out var s) && !s.Data.reduceMotion)
                    EventBus.Publish(new ToastRequestedEvent { MessageKey = "CRASH!", Duration = 1f });
            }
        }
    }
}
