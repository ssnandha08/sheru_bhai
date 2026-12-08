using UnityEngine;

namespace Sheru.Core
{
    /// <summary>
    /// The transform cameras should follow right now (player, vehicle, cinematic target).
    /// Set by whoever owns control: PlayerController on spawn/exit, VehicleBase on enter,
    /// cutscene director on cinematic start. Avoids camera → gameplay assembly references.
    /// </summary>
    public static class FocusTarget
    {
        public static Transform Current { get; private set; }

        public static void Set(Transform t) => Current = t;
        public static void ClearIf(Transform t) { if (Current == t) Current = null; }
    }
}
