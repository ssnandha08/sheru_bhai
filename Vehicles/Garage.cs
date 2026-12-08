using System.Collections.Generic;
using Sheru.Core;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Garage + vehicle collection (section 7): buy (free — unlimited money),
    /// store, favourite, paint, upgrades, plate/horn/radio, summon with cooldown.
    /// Owned ids persist through SaveData.ownedVehicleIds (Step 7/8 provider).
    /// </summary>
    public sealed class Garage
    {
        private static Garage _instance;
        public static Garage Instance => _instance ??= new Garage();

        public readonly List<string> Owned = new List<string>();
        public string FavouriteId = "car_0";
        public string CurrentParkedId = "";

        private float _lastSummonAt = -999f;
        public float SummonCooldownSeconds = 30f; // only in Realistic Money mode (section 7)

        private Garage()
        {
            // Starter garage (section 4/7: everything affordable; ship a fun starter set).
            Owned.Add("car_0");          // Sparrow Hatch
            Owned.Add("chhota_auto");    // rickshaw
            Owned.Add("bike_0");
            Owned.Add("boat_0");
            Owned.Add("heli_0");
            Owned.Add("plane_0");
        }

        public bool Owns(string id) => Owned.Contains(id);

        /// <summary>Purchase — free in Unlimited Money mode; tracked as "spent" for fun stats.</summary>
        public bool Buy(string id)
        {
            if (Owns(id)) return false;
            var data = VehicleData.Get(id);

            bool realistic = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.realisticMoneyMode;
            if (realistic)
            {
                // Realistic mode: charge a nominal price (balance pass in Step 18).
                long price = 5000;
                if (ServiceLocator.TryGet<ISaveService>(out var save)) save.RegisterSpending(price);
            }
            else
            {
                // Unlimited money: register a playful "spent" amount for stats (section 5).
                if (ServiceLocator.TryGet<ISaveService>(out var save)) save.RegisterSpending(999999);
            }

            Owned.Add(id);
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"BOUGHT {data.displayName}!", Duration = 2.5f });
            return true;
        }

        // ------------------------------------------------------------ customisation (section 7)

        public void Paint(string id, Color color)
        {
            var v = VehicleData.Get(id);
            v.bodyColor = color;
        }

        public void Upgrade(string id, System.Action<VehicleData> mutate, string label)
        {
            var v = VehicleData.Get(id);
            mutate?.Invoke(v);
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"UPGRADED {label}", Duration = 1.5f });
        }

        public void SetPlate(string id, string plate)
        {
            if (string.IsNullOrEmpty(plate) || plate.Length > 10) return;
            VehicleData.Get(id).plateText = plate.ToUpperInvariant();
        }

        // ------------------------------------------------------------ summon (section 7)

        /// <summary>Spawns an owned vehicle ~12 m ahead of the player. Cooldown only in Realistic Mode.</summary>
        public VehicleBase Summon(string id, Vector3 playerPos, Vector3 playerForward)
        {
            if (!Owns(id)) return null;

            bool realistic = ServiceLocator.TryGet<ISettingsService>(out var s) && s.Data.realisticMoneyMode;
            if (realistic && Time.time - _lastSummonAt < SummonCooldownSeconds)
            {
                EventBus.Publish(new ToastRequestedEvent { MessageKey = "SUMMON COOLDOWN", Duration = 1.5f });
                return null;
            }

            Vector3 pos = playerPos + playerForward * 12f;
            // Ground-snap: raycast down so cars don't spawn floating.
            if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out var hit, 20f))
                pos = hit.point + Vector3.up * 0.6f;

            var ctrl = VehicleFactory.Create(id, pos, Quaternion.LookRotation(playerForward));
            _lastSummonAt = Time.time;
            EventBus.Publish(new ToastRequestedEvent { MessageKey = $"SUMMONED {ctrl.Data.displayName}", Duration = 2f });
            return ctrl;
        }
    }
}
