using Sheru.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sheru.Player
{
    /// <summary>One frame of merged player input (touch + gamepad + keyboard).</summary>
    public struct PlayerInputFrame
    {
        public Vector2 Move;          // -1..1
        public Vector2 Look;          // camera delta this frame
        public bool Attack, AttackHeld, Heavy, Jump, Interact, Aim, Roar;
        public bool EnterVehicle, Horn, CameraSwitch, Nitro, Handbrake, Pause;
        public float Throttle, Brake, Steering;
    }

    /// <summary>
    /// Merges TouchInputState (mobile HUD, Step 3) with the Input System actions
    /// (gamepad/keyboard, this step). Touch wins when both are active.
    /// Lives in the Player assembly; gameplay controllers read <see cref="Current"/>.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        /// <summary>Merged frame — also published to Core.MergedInput for other assemblies.</summary>
        public static PlayerInputFrame Current => _current;
        private static PlayerInputFrame _current;

        public static PlayerInputHandler Instance { get; private set; }

        private SheruInputActions _actions;
        private bool _gamepadActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[PlayerInputHandler]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PlayerInputHandler>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _actions = new SheruInputActions();
            _actions.Enable();

            // Track whether a gamepad/keyboard is driving input (for UI hints).
            InputSystem.onActionChange += OnActionChange;
        }

        private void OnDestroy()
        {
            InputSystem.onActionChange -= OnActionChange;
            _actions?.Dispose();
            if (Instance == this) Instance = null;
        }

        private void OnActionChange(object action, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed) return;
            if (action is InputAction ia && ia.actionMap?.name == "Sheru")
            {
                // Any gamepad-performed action marks controllers active.
                if (ia.activeControl?.device is Gamepad) _gamepadActive = true;
            }
        }

        private void Update()
        {
            var f = new PlayerInputFrame();
            var t = TouchInputState;

            // --- movement: touch joystick wins, else left stick / WASD ---
            f.Move = t.Move.sqrMagnitude > 0.01f ? t.Move : _actions.Map["Move"].ReadValue<Vector2>();

            // --- look: touch look-pad delta, else right stick / mouse ---
            f.Look = t.LookActive && t.Look.sqrMagnitude > 0f
                ? t.Look
                : _actions.Map["Look"].ReadValue<Vector2>();

            // --- action edges: OR of touch edge-flags and Input System presses ---
            bool kbAttack = _actions.Map["Attack"].WasPressedThisFrame();
            f.Attack = t.Attack || kbAttack;
            f.AttackHeld = t.AttackHeld || _actions.Map["Attack"].IsPressed();
            f.Heavy = t.HeavyAttack || _actions.Map["Heavy"].WasPressedThisFrame();
            f.Jump = t.Jump || _actions.Map["Jump"].WasPressedThisFrame();
            f.Interact = t.Interact || _actions.Map["Interact"].WasPressedThisFrame();
            f.Aim = t.Aim || _actions.Map["Aim"].IsPressed();
            f.Roar = t.Roar || _actions.Map["Roar"].WasPressedThisFrame();
            f.EnterVehicle = t.EnterVehicle || _actions.Map["EnterVehicle"].WasPressedThisFrame();
            f.Horn = t.Horn || _actions.Map["Horn"].WasPressedThisFrame();
            f.CameraSwitch = t.CameraSwitch || _actions.Map["CameraSwitch"].WasPressedThisFrame();
            f.Nitro = t.Nitro || _actions.Map["Nitro"].IsPressed();
            f.Handbrake = t.Handbrake || _actions.Map["Handbrake"].IsPressed();
            f.Pause = _actions.Map["Pause"].WasPressedThisFrame();

            // --- driving: pedals from touch (wheel mode buttons) or triggers/sticks ---
            f.Throttle = Mathf.Max(t.Throttle, _actions.Map["Throttle"].ReadValue<float>());
            f.Brake = Mathf.Max(t.Brake, _actions.Map["Brake"].ReadValue<float>());
            f.Steering = Mathf.Abs(t.Steering) > 0.01f
                ? t.Steering
                : _actions.Map["Steering"].ReadValue<float>();

            _current = f;

            // Mirror into Core so Combat/Vehicles (which cannot reference Player) can read input.
            MergedInput.Current = new InputFrame
            {
                Move = f.Move, Look = f.Look,
                Attack = f.Attack, AttackHeld = f.AttackHeld, Heavy = f.Heavy,
                Jump = f.Jump, Interact = f.Interact, Aim = f.Aim, Roar = f.Roar,
                EnterVehicle = f.EnterVehicle, Horn = f.Horn, CameraSwitch = f.CameraSwitch,
                Nitro = f.Nitro, Handbrake = f.Handbrake, Pause = f.Pause,
                Throttle = f.Throttle, Brake = f.Brake, Steering = f.Steering
            };
        }
    }
}
