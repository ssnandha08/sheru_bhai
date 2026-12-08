using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Base for all vehicles (section 7): enter/exit, driver seat, focus-target handoff,
    /// damage/repair, horn, nitro charge, radio hook, teleport-summon support.
    /// Subclasses (Car/Bike/Boat/Heli/Plane) implement drive controls only.
    /// </summary>
    public abstract class VehicleBase : MonoBehaviour
    {
        [SerializeField] protected VehicleData data;
        [SerializeField] protected Transform seatPoint;
        [SerializeField] protected Transform exitPoint;

        public VehicleData Data => data;

        /// <summary>Wired by VehicleFactory while the GameObject is still inactive
        /// (so Awake sees the correct data).</summary>
        public void SetData(VehicleData d) { if (d != null) data = d; }
        public bool HasDriver { get; private set; }
        public bool IsWrecked { get; private set; }
        public float Health01 { get; private set; } = 1f;

        protected GameObject Driver;
        protected float NitroCharge = 1f;

        protected virtual void Awake()
        {
            if (data == null) data = VehicleData.Get("taxi_yellow");
            if (seatPoint == null)
            {
                var s = new GameObject("Seat");
                s.transform.SetParent(transform, false);
                s.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                seatPoint = s.transform;
            }
            if (exitPoint == null)
            {
                var e = new GameObject("Exit");
                e.transform.SetParent(transform, false);
                e.transform.localPosition = new Vector3(-1.6f, 0.5f, 0f);
                exitPoint = e.transform;
            }
        }

        /// <summary>Called by PlayerController on Interact (section 7 enter flow).</summary>
        public bool TryEnter(GameObject driver)
        {
            if (HasDriver || IsWrecked || driver == null) return false;
            HasDriver = true;
            Driver = driver;

            // Park player physics/visuals inside the seat.
            var cc = driver.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            var vis = driver.transform.Find("AvatarVisual");
            if (vis != null) vis.gameObject.SetActive(false);
            driver.transform.SetPositionAndRotation(seatPoint.position, seatPoint.rotation);
            driver.transform.SetParent(transform, true);

            FocusTarget.Set(transform);
            EventBus.Publish(new VehicleStateChangedEvent { Entered = true, VehicleId = data.id, SeatIndex = 0 });
            OnEnter();
            return true;
        }

        public void TryExit()
        {
            if (!HasDriver) return;
            HasDriver = false;

            if (Driver != null)
            {
                Driver.transform.SetParent(null);
                var cc = Driver.GetComponent<CharacterController>();
                Vector3 pos = exitPoint != null ? exitPoint.position : transform.position + transform.left * 2f;
                if (cc != null)
                {
                    // Nudge out so the CharacterController doesn't embed in geometry.
                    cc.enabled = true;
                    cc.transform.position = pos + Vector3.up * 0.3f;
                }
                var vis = Driver.transform.Find("AvatarVisual");
                if (vis != null) vis.gameObject.SetActive(true);
                FocusTarget.Set(Driver.transform);
                Driver = null;
            }

            OnExit();
            EventBus.Publish(new VehicleStateChangedEvent { Entered = false, VehicleId = data.id, SeatIndex = 0 });
        }

        protected virtual void OnEnter() { }
        protected virtual void OnExit() { }

        protected virtual void Update()
        {
            if (!HasDriver || IsWrecked) return;

            // Exit input
            if (MergedInput.Current.Interact) { TryExit(); return; }

            // Horn
            if (MergedInput.Current.Horn) OnHorn();

            // Nitro recharge (section 7)
            if (NitroCharge < 1f) NitroCharge = Mathf.Min(1f, NitroCharge + Time.deltaTime * 0.08f);

            // Radio cycle hook (Step 13).
            if (MergedInput.Current.CameraSwitch) OnCameraSwitch();
        }

        protected bool IsNitroActive()
        {
            if (!data.nitroCapable || !MergedInput.Current.Nitro || NitroCharge <= 0.01f) return false;
            NitroCharge -= Time.deltaTime * 0.35f;
            return true;
        }

        /// <summary>Merged drive input: joystick axes, pedals, gamepad triggers/tilt (section 7).</summary>
        protected void GetDriveInput(out float throttle, out float brake, out float steering)
        {
            var i = MergedInput.Current;

            // Joystick Y = throttle/brake when driving (touch), X = steering.
            float joyT = i.Move.y;
            float joyS = i.Move.x;

            throttle = Mathf.Max(0f, Mathf.Max(i.Throttle, joyT));
            brake = Mathf.Max(0f, Mathf.Max(i.Brake, -joyT));

            steering = Mathf.Abs(i.Steering) > 0.01f ? i.Steering : joyS;

            // Tilt steering mode (section 7).
            if (ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.steeringMode == (int)SteeringMode.Tilt)
            {
                Vector3 accel = Input.acceleration;
                steering = Mathf.Clamp(accel.x * 1.6f, -1f, 1f);
            }
        }

        public virtual void ApplyDamage(float amount)
        {
            if (IsWrecked) return;
            // Toughness reduces damage (section 7 visual-only damage).
            float mult = 1f - Mathf.Clamp01(data != null ? data.toughness : 0.5f) * 0.5f;
            Health01 = Mathf.Clamp01(Health01 - amount * mult * 0.01f);
            if (Health01 <= 0f) Wreck();
        }

        protected virtual void Wreck()
        {
            IsWrecked = true;
            TryExit();
            // Anime wreck: poof-smoke + disable controls (repair at garage, section 7).
            EventBus.Publish(new ToastRequestedEvent { MessageKey = "VEHICLE_WRECKED", Duration = 2.5f });
        }

        public void Repair()
        {
            IsWrecked = false;
            Health01 = 1f;
        }

        protected virtual void OnHorn()
        {
            // Short honk: toast + audio hook in Step 13.
            if (Time.frameCount % 30 == 0)
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "HONK!", Duration = 0.6f });
        }

        protected virtual void OnCameraSwitch() { }

        /// <summary>Summary used by garage UI and spawn menu.</summary>
        public string StatusLine() =>
            $"{data.displayName} · {(IsWrecked ? "WRECKED" : Mathf.RoundToInt(Health01 * 100) + "%")} · {data.EffectiveTopSpeed:0} kph";
    }
}
