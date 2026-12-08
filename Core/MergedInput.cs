using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// One frame of merged player input, owned by Core so EVERY gameplay assembly
    /// (Combat, Vehicles, Player) can read it without cross-references.
    /// Written once per frame by Player.PlayerInputHandler (Player assembly).
    /// </summary>
    public struct InputFrame
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Attack, AttackHeld, Heavy, Jump, Interact, Aim, Roar;
        public bool EnterVehicle, Horn, CameraSwitch, Nitro, Handbrake, Pause;
        public float Throttle, Brake, Steering;
    }

    public static class MergedInput
    {
        public static InputFrame Current;

        /// <summary>Convenience for edge-flag consumers (mirrors TouchInputState contract).</summary>
        public static bool AttackPressed => Current.Attack;
    }
}
