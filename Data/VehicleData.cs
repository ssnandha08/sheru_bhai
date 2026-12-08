using System;
using UnityEngine;

namespace Sheru.Data
{
    public enum VehicleClass { Car, Bike, Boat, Helicopter, Plane, Extra }

    /// <summary>Vehicle definition (section 7): class stats, customisation, flight flags.</summary>
    [CreateAssetMenu(fileName = "Vehicle", menuName = "Sheru/Vehicle")]
    public class VehicleData : ScriptableObject
    {
        public string id = "golden_rickshaw";
        public string displayName = "Golden Rickshaw";
        public VehicleClass vehicleClass = VehicleClass.Car;

        [Header("Stats (0..1 arcade ratings)")]
        public float topSpeedKph = 140f;
        public float acceleration = 0.6f;      // 0..1
        public float handling = 0.6f;          // 0..1
        public float toughness = 0.5f;         // damage resistance
        public int seats = 4;

        [Header("Special")]
        public bool nitroCapable = true;
        public bool hoverMode;                 // flying cars (section 7)
        public bool isGold;                    // lion-themed gold cars
        public bool isItasha;                  // anime art-cars

        [Header("Flight (heli/plane)")]
        public float maxAltitude = 400f;
        public float takeoffSpeedKph = 90f;
        public bool autoStabilize;             // arcade easy mode (section 7)
        public bool hasRunwayGear = true;

        [Header("Visual")]
        public Color bodyColor = new Color(0.9f, 0.75f, 0.2f);
        public Color neonColor = new Color(0.2f, 1f, 0.6f);

        [Header("Garage upgrades (section 7)")]
        public int engineLevel = 1;            // 1..5
        public int nitroLevel = 1;
        public int tyreLevel = 1;
        public int suspensionLevel = 1;
        public bool neonUnderglow;
        public string plateText = "SHERU 01";
        public string hornId = "honk_classic";
        public string radioStationId = "";

        /// <summary>Effective top speed after engine upgrades (+8 % per level above 1).</summary>
        public float EffectiveTopSpeed => topSpeedKph * (1f + 0.08f * Mathf.Max(0, engineLevel - 1));

        private static System.Collections.Generic.Dictionary<string, VehicleData> _catalog;

        public static VehicleData Get(string id)
        {
            _catalog ??= VehicleCatalog.Build();
            return _catalog.TryGetValue(id, out var v) ? v : _catalog["taxi_yellow"];
        }

        public static System.Collections.Generic.Dictionary<string, VehicleData> Catalog =>
            _catalog ??= VehicleCatalog.Build();
    }
}
