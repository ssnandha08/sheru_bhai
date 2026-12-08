using System.Collections.Generic;
using Sheru.Core;
using UnityEngine;

namespace Sheru.Empire
{
    /// <summary>
    /// Properties across the city (section 10): apartments, mansions, clubs, shops,
    /// islands — all affordable with unlimited money. Each grants a safe house
    /// (wardrobe = hideout heat clear), a garage spawn point, and empire income flavour.
    /// </summary>
    public sealed class PropertySystem : MonoBehaviour, ISaveContributor
    {
        public static PropertySystem Instance { get; private set; }

        public class Property
        {
            public string id;
            public string name;
            public string kind;       // Apartment | Mansion | Club | Shop | Island
            public Vector3 position;
            public long price;        // shown for flavour; free under ∞ (section 5)
            public bool owned;
        }

        public readonly List<Property> Properties = new List<Property>(14);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[PropertySystem]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PropertySystem>();
        }

        private void Awake()
        {
            Instance = this;
            SaveRegistry.Register(this);
            Build();
        }

        private void OnDestroy() => SaveRegistry.Unregister("properties");

        private void Build()
        {
            void Add(string id, string name, string kind, Vector3 pos, long price)
                => Properties.Add(new Property { id = id, name = name, kind = kind, position = pos, price = price });

            Add("p_flat_bazaar", "Bazaar Flat", "Apartment", new Vector3(1350f, 0f, 950f), 25_000);
            Add("p_mansion_sakura", "Sakura Mansion", "Mansion", new Vector3(-980f, 0f, 1680f), 450_000);
            Add("p_club_neon", "Club Laila", "Club", new Vector3(80f, 0f, -140f), 900_000);
            Add("p_shop_tea", "Chai Point Shop", "Shop", new Vector3(1420f, 0f, 860f), 60_000);
            Add("p_island_private", "Private Island", "Island", new Vector3(2200f, 0f, -2200f), 5_000_000);
            Add("p_flat_harbor", "Harbor Loft", "Apartment", new Vector3(1760f, 0f, -350f), 80_000);
            Add("p_mansion_fortress_view", "Fortress View Villa", "Mansion", new Vector3(-1750f, 0f, 1800f), 650_000);
            Add("p_shop_garage", "Gudda's Annex", "Shop", new Vector3(1500f, 0f, 1000f), 120_000);
            Add("p_club_sakura", "Sakura Lounge", "Club", new Vector3(-850f, 0f, 1550f), 700_000);
            Add("p_flat_desert", "Desert Dome Home", "Apartment", new Vector3(-1650f, 0f, -840f), 40_000);
            Add("p_island_jungle", "Jungle River House", "Island", new Vector3(560f, 0f, -1750f), 300_000);
            Add("p_mansion_airport", "Hangar Home", "Mansion", new Vector3(1840f, 0f, 1620f), 520_000);
            Add("p_shop_bazaar2", "Sweet Shop", "Shop", new Vector3(1470f, 0f, 930f), 45_000);
            Add("p_club_harbor", "Dockside Den", "Club", new Vector3(1880f, 0f, -430f), 380_000);
        }

        public bool Buy(string id)
        {
            var p = Properties.Find(x => x.id == id);
            if (p == null || p.owned) return false;
            p.owned = true;

            // Unlimited money: playful "spent" tracking only (section 5).
            if (ServiceLocator.TryGet<ISaveService>(out var save)) save.RegisterSpending(p.price);

            EventBus.Publish(new ToastRequestedEvent
            { MessageKey = $"BOUGHT {p.name} ({p.kind}) — ∞ well spent!", Duration = 3f });
            return true;
        }

        /// <summary>Near a property = safe house: clears heat (section 10 wardrobe/safehouse).</summary>
        private void Update()
        {
            var focus = FocusTarget.Current;
            if (focus == null) return;
            foreach (var p in Properties)
            {
                if (!p.owned) continue;
                if ((p.position - focus.position).sqrMagnitude < 6f * 6f)
                {
                    Wanted.WantedSystem.Instance?.EnterHideout();
                    break;
                }
            }
        }

        // --- save ---
        string ISaveContributor.Id => "properties";
        public void Write(SaveData data)
        {
            data.ownedPropertyIds.Clear();
            foreach (var p in Properties) if (p.owned) data.ownedPropertyIds.Add(p.id);
        }

        public void Read(SaveData data)
        {
            if (data.ownedPropertyIds == null) return;
            foreach (var p in Properties) p.owned = data.ownedPropertyIds.Contains(p.id);
        }
    }
}
