using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// Shared touch-control state (Step 3). Lives in Core so BOTH the UI assembly
    /// (which writes joystick/button values) and the Player assembly (which reads them)
    /// can access it without a hard assembly dependency on the Input System package.
    /// Values are frame-coherent: written during input update, read in player Update.
    /// </summary>
    public static class TouchInputState
    {
        // --- locomotion ---
        public static Vector2 Move;          // virtual joystick -1..1 (left stick)
        public static Vector2 Look;          // right-side drag look delta (pixels-normalised)
        public static bool LookActive;

        // --- buttons (edge flags cleared at end of frame by InputFrameEnd) ---
        public static bool Attack;
        public static bool AttackHeld;
        public static bool HeavyAttack;
        public static bool Jump;
        public static bool Interact;
        public static bool Aim;
        public static bool Roar;             // special ability button
        public static bool EnterVehicle;
        public static bool Horn;
        public static bool CameraSwitch;
        public static bool Nitro;
        public static bool Handbrake;

        // --- driving ---
        public static float Throttle;        // 0..1 pedal
        public static float Brake;           // 0..1 pedal
        public static float Steering;        // -1..1 (wheel buttons mode)

        private static bool _frameActive;

        /// <summary>Called once per frame by the HUD after all input is gathered.</summary>
        public static void EndFrame()
        {
            Attack = false;
            HeavyAttack = false;
            Jump = false;
            Interact = false;
            Roar = false;
            EnterVehicle = false;
            Horn = false;
            CameraSwitch = false;
            Look = Vector2.zero;
            LookActive = false;
            _frameActive = false;
        }

        /// <summary>True at least once per frame — used by handlers to consume edges.</summary>
        public static bool FrameActive => _frameActive;
        public static void MarkFrame() => _frameActive = true;

        /// <summary>Full reset (pause menu, avatar switch, tests).</summary>
        public static void ResetAll()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            Attack = AttackHeld = HeavyAttack = Jump = Interact = Aim = false;
            Roar = EnterVehicle = Horn = CameraSwitch = Nitro = Handbrake = false;
            Throttle = Brake = Steering = 0f;
            LookActive = false;
        }
    }

    /// <summary>Runs after all UI input each frame so edge flags clear consistently.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class TouchInputFrameEnd : MonoBehaviour
    {
        private static TouchInputFrameEnd _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (_instance != null) return;
            var go = new GameObject("[TouchInputFrameEnd]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TouchInputFrameEnd>();
        }

        private void LateUpdate() => TouchInputState.EndFrame();
    }
}
