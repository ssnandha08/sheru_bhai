using Sheru.Core;
using UnityEngine;

namespace Sheru.Vehicles
{
    /// <summary>
    /// Vehicle-side reaction to mission rewards (section 6): unlocks granted by
    /// MissionRewardGrantedEvent, plus the garage save slice (owned ids, favourite).
    /// </summary>
    public sealed class RewardReceiver : MonoBehaviour, ISaveContributor
    {
        public static RewardReceiver Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[VehicleRewardReceiver]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<RewardReceiver>();
        }

        private void Awake()
        {
            Instance = this;
            SaveRegistry.Register(this);
            EventBus.Subscribe<MissionRewardGrantedEvent>(OnReward);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<MissionRewardGrantedEvent>(OnReward);
            SaveRegistry.Unregister("garage");
            if (Instance == this) Instance = null;
        }

        private void OnReward(MissionRewardGrantedEvent e)
        {
            if (string.IsNullOrEmpty(e.UnlockVehicleId)) return;
            var g = Garage.Instance;
            if (g.Owns(e.UnlockVehicleId)) return;
            g.Owned.Add(e.UnlockVehicleId);
            var data = Data.VehicleData.Get(e.UnlockVehicleId);
            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"UNLOCKED VEHICLE: {data.displayName}", Duration = 3.5f });
        }

        // --- save slice ---
        string ISaveContributor.Id => "garage";

        public void Write(SaveData data)
        {
            data.ownedVehicleIds.Clear();
            data.ownedVehicleIds.AddRange(Garage.Instance.Owned);
        }

        public void Read(SaveData data)
        {
            if (data.ownedVehicleIds == null || data.ownedVehicleIds.Count == 0) return;
            Garage.Instance.Owned.Clear();
            Garage.Instance.Owned.AddRange(data.ownedVehicleIds);
        }
    }
}
