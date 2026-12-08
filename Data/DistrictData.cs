using UnityEngine;

namespace Sheru.Data
{
    public enum DistrictId
    {
        NeonStrip, OldBazaar, Harbor, SakuraHeights,
        DesertOutskirts, JungleValley, AirportIsland, SheruFortress
    }

    /// <summary>
    /// 5 km × 5 km world = 25 km² (section 3). District layout: Neon Strip at the
    /// centre, the other seven arranged as 51° sectors around it. Procedural chunks,
    /// traffic, music mood and mission tags all key off this.
    /// </summary>
    public static class DistrictMap
    {
        public const float WorldHalf = 2500f;      // ±2500 m → 5 km × 5 km
        public const float NeonRadius = 900f;

        public static DistrictId GetDistrict(Vector3 worldPos)
        {
            float r = Mathf.Sqrt(worldPos.x * worldPos.x + worldPos.z * worldPos.z);
            if (r < NeonRadius) return DistrictId.NeonStrip;

            float ang = Mathf.Atan2(worldPos.z, worldPos.x) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            int sector = Mathf.FloorToInt(ang / (360f / 7f)); // 7 sectors
            return sector switch
            {
                0 => DistrictId.OldBazaar,
                1 => DistrictId.Harbor,
                2 => DistrictId.SakuraHeights,
                3 => DistrictId.DesertOutskirts,
                4 => DistrictId.JungleValley,
                5 => DistrictId.AirportIsland,
                _ => DistrictId.SheruFortress
            };
        }

        public static string DisplayName(DistrictId id) => id switch
        {
            DistrictId.NeonStrip => "Neon Strip",
            DistrictId.OldBazaar => "Old Bazaar",
            DistrictId.Harbor => "Harbor & Docks",
            DistrictId.SakuraHeights => "Sakura Heights",
            DistrictId.DesertOutskirts => "Desert Outskirts",
            DistrictId.JungleValley => "Jungle Valley",
            DistrictId.AirportIsland => "Airport Island",
            _ => "Sheru Fortress"
        };

        /// <summary>Base ground/prop palette per district (section 3 theming).</summary>
        public static Color GroundColor(DistrictId id) => id switch
        {
            DistrictId.NeonStrip => new Color(0.22f, 0.22f, 0.26f),
            DistrictId.OldBazaar => new Color(0.55f, 0.45f, 0.3f),
            DistrictId.Harbor => new Color(0.3f, 0.38f, 0.42f),
            DistrictId.SakuraHeights => new Color(0.45f, 0.55f, 0.4f),
            DistrictId.DesertOutskirts => new Color(0.78f, 0.68f, 0.45f),
            DistrictId.JungleValley => new Color(0.2f, 0.42f, 0.22f),
            DistrictId.AirportIsland => new Color(0.45f, 0.47f, 0.5f),
            _ => new Color(0.4f, 0.36f, 0.34f)
        };
    }
}
