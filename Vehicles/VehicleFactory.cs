using Sheru.Data;
using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Builds vehicle GameObjects at runtime from VehicleData (section 7):
    /// chassis box + wheels/rotors placeholder geometry + the right controller.
    /// Real vehicle models replace the "Chassis" child later.
    /// </summary>
    public static class VehicleFactory
    {
        public static VehicleBase Create(string vehicleId, Vector3 position, Quaternion rotation)
        {
            var data = VehicleData.Get(vehicleId);

            var root = new GameObject($"Vehicle_{data.id}");
            root.transform.SetPositionAndRotation(position, rotation);
            root.layer = LayerMask.NameToLayer("Default"); // set to "Vehicle" layer when defined
            root.SetActive(false); // components Awake AFTER SetData below

            // --- chassis ---
            Vector3 chassisSize = data.vehicleClass switch
            {
                VehicleClass.Bike => new Vector3(0.5f, 0.6f, 1.9f),
                VehicleClass.Boat => new Vector3(2.4f, 1.1f, 5.5f),
                VehicleClass.Helicopter => new Vector3(2.2f, 2.0f, 5.0f),
                VehicleClass.Plane => new Vector3(1.4f, 1.6f, 7.5f),
                VehicleClass.Extra => new Vector3(1.6f, 1.6f, 3.2f),
                _ => new Vector3(1.9f, 1.1f, 4.3f)
            };

            var chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis";
            DestroyColliderSafe(chassis);
            chassis.transform.SetParent(root.transform, false);
            chassis.transform.localPosition = new Vector3(0f, chassisSize.y * 0.55f + 0.25f, 0f);
            chassis.transform.localScale = chassisSize;
            ApplyColor(chassis, data.bodyColor);

            // Cockpit/canopy hint
            var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            canopy.name = "Canopy";
            DestroyColliderSafe(canopy);
            canopy.transform.SetParent(root.transform, false);
            canopy.transform.localPosition = chassis.transform.localPosition + new Vector3(0f, chassisSize.y * 0.6f, -0.2f);
            canopy.transform.localScale = new Vector3(chassisSize.x * 0.8f, chassisSize.y * 0.5f, chassisSize.z * 0.45f);
            ApplyColor(canopy, new Color(0.55f, 0.8f, 1f, 1f));

            // Neon underglow block (section 7 garage)
            if (data.neonUnderglow)
            {
                var neon = GameObject.CreatePrimitive(PrimitiveType.Cube);
                neon.name = "Neon";
                DestroyColliderSafe(neon);
                neon.transform.SetParent(root.transform, false);
                neon.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                neon.transform.localScale = new Vector3(chassisSize.x * 0.9f, 0.08f, chassisSize.z * 0.9f);
                ApplyColor(neon, data.neonColor);
            }

            // --- physical body ---
            var rb = root.AddComponent<Rigidbody>();
            var box = root.AddComponent<BoxCollider>();
            box.center = chassis.transform.localPosition;
            box.size = chassisSize + new Vector3(0.2f, 0.2f, 0.4f);

            // --- controller per class ---
            VehicleBase ctrl = data.vehicleClass switch
            {
                VehicleClass.Bike => root.AddComponent<BikeController>(),
                VehicleClass.Boat => root.AddComponent<BoatController>(),
                VehicleClass.Helicopter => root.AddComponent<HeliController>(),
                VehicleClass.Plane => root.AddComponent<PlaneController>(),
                _ => root.AddComponent<CarController>()
            };

            // Wire data (serialized field set via reflection-free path: VehicleBase exposes it).
            ctrl.SetData(data);

            // Engine audio (section 13 spatial engine sounds).
            root.AddComponent<Audio.EngineSound>();

            // Gold / itasha tint override
            if (data.isGold) ApplyColor(chassis, new Color(1f, 0.84f, 0.2f));

            root.SetActive(true);
            return ctrl;
        }

        private static void ApplyColor(GameObject go, Color c)
        {
            if (!go.TryGetComponent<Renderer>(out var r)) return;
            var mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }

        private static void DestroyColliderSafe(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }
    }
}
