using System;
using UnityEngine;

namespace Sheru.Data
{
    public enum NpcRole { Story, Side, Repeatable, Boss, Vendor }
    public enum RelationshipLevel { Stranger = 0, Friend = 1, Partner = 2, Family = 3 }

    /// <summary>
    /// Mission-giver NPC definition (section 6: 25+ named givers, relationships,
    /// phone calls, Hinglish voice lines). Instances built in code by NpcRegistry.
    /// </summary>
    [CreateAssetMenu(fileName = "NPC", menuName = "Sheru/NPC")]
    public class NPCData : ScriptableObject
    {
        public string id = "don_kapoor";
        public string displayName = "Don Kapoor";
        [TextArea] public string tagline = "Old crime boss. White suit. Holds a cat.";
        public NpcRole role = NpcRole.Story;
        public Color portraitColor = Color.white;
        public Color worldBodyColor = Color.white;

        [Header("Relationship (section 6)")]
        public int relationshipPointsPerMission = 10;
        public string[] unlockableMissionIds = Array.Empty<string>();

        [Header("Voice (Hinglish lines, section 4)")]
        public string greetingLine = "Arre Sheru, aa gaya tu!";
        public string farewellLine = "Jaldi aana, kaam pending hai.";

        private static System.Collections.Generic.Dictionary<string, NPCData> _all;

        public static NPCData Get(string id)
        {
            _all ??= Build();
            return _all.TryGetValue(id, out var n) ? n : _all["mama_rani"];
        }

        public static NPCData[] All
        {
            get { _all ??= Build(); var arr = new NPCData[_all.Count]; _all.Values.CopyTo(arr, 0); return arr; }
        }

        private static System.Collections.Generic.Dictionary<string, NPCData> Build()
        {
            var d = new System.Collections.Generic.Dictionary<string, NPCData>();
            void Add(string id, string name, string tag, NpcRole role, Color portrait, string greet)
            {
                var n = ScriptableObject.CreateInstance<NPCData>();
                n.id = id; n.displayName = name; n.tagline = tag; n.role = role;
                n.portraitColor = portrait; n.worldBodyColor = portrait;
                n.greetingLine = greet;
                n.name = $"NPC_{id}";
                d[id] = n;
            }

            // --- Main story + core cast (section 6 list) ---
            Add("don_kapoor", "Don Kapoor", "Old crime boss, white suit, holds a cat.", NpcRole.Story,
                new Color(0.95f, 0.95f, 0.92f), "Sheru beta, shehar tumhara hai ab.");
            Add("mama_rani", "Mama Rani", "Street-food queen. Delivery & side jobs, funny and warm.", NpcRole.Repeatable,
                new Color(0.4f, 0.85f, 0.45f), "Arey Sheru! Biryani thandi ho rahi hai!");
            Add("hacker_pinky", "Hacker Pinky", "Neon-pink teen hacker. Tech & heist missions.", NpcRole.Side,
                new Color(1f, 0.45f, 0.75f), "Boss, firewall ka password hai 'laddoo'.");
            Add("chief_rao", "Police Chief Rao", "Undercover & law-side missions.", NpcRole.Story,
                new Color(0.35f, 0.5f, 0.85f), "Sheru... aaj ke liye truce.");
            Add("captain_sky", "Captain Sky", "Airport boss. Flying & smuggling runs.", NpcRole.Side,
                new Color(0.55f, 0.8f, 1f), "Runway khali hai, chalao engine!");
            Add("gudda", "Mechanic Gudda", "Garage owner. Cars, races, collections.", NpcRole.Vendor,
                new Color(0.95f, 0.7f, 0.25f), "Bhai, ek aur upgrade free hai!");
            Add("babu", "Fisherman Babu", "Boats, fishing & treasure missions.", NpcRole.Side,
                new Color(0.4f, 0.75f, 0.85f), "Samundar mein cheez mili hai, dekhoge?");
            Add("sensei_ryu", "Sensei Ryu", "Martial arts master. Training & boss fights.", NpcRole.Side,
                new Color(0.9f, 0.35f, 0.3f), "Pehle paired chappal se practice karo.");
            Add("madam_mirchi", "Madam Mirchi", "Casino owner. Heists & VIP escorts.", NpcRole.Side,
                new Color(1f, 0.5f, 0.6f), "Aaj luck tumhare saath hai, Sheru.");
            Add("dr_khopdi", "Dr. Khopdi", "Mad scientist. Robots & gadget comedy.", NpcRole.Side,
                new Color(0.65f, 0.9f, 0.6f), "Robot ko mat chedo... o chhod diya!");

            // --- Extended cast (reaches 25 givers, section 6) ---
            Add("chachi_munni", "Chachi Munni", "Gossip queen of Old Bazaar. Errands with masala.", NpcRole.Repeatable,
                new Color(0.95f, 0.6f, 0.75f), "Sun na, ek kaam hai chhota sa...");
            Add("tai_kamala", "Tai Kamala", "Harbor union boss. Cargo contracts.", NpcRole.Side,
                new Color(0.7f, 0.6f, 0.5f), "Container khali nahi jaane denge.");
            Add("prof_chanda", "Prof. Chanda", "Aircraft museum curator. Sky jobs.", NpcRole.Side,
                new Color(0.8f, 0.85f, 1f), "History udhata hai aaj.");
            Add("bhaiya_lal", "Bhaiya Lal", "Desert drag-strip bookie. Races.", NpcRole.Repeatable,
                new Color(0.95f, 0.55f, 0.3f), "Bet lagao, race shuru!");
            Add("zoya", "Zoya", "Sakura Heights socialite. Escort & fashion.", NpcRole.Side,
                new Color(1f, 0.75f, 0.9f), "Gala shuru hone wala hai, darling.");
            Add("inspector_kadam", "Inspector Kadam", "Honest cop. Undercover stings.", NpcRole.Side,
                new Color(0.45f, 0.55f, 0.7f), "Is baar saboot chahiye, Sheru.");
            Add("kabir", "Kabir", "Rival gang defector. Gang wars.", NpcRole.Side,
                new Color(0.6f, 0.4f, 0.8f), "Syndicate se tang aa gaya hoon.");
            Add("mali_master", "Mali Master", "Jungle ranger. Temple & lion shrine secrets.", NpcRole.Side,
                new Color(0.35f, 0.75f, 0.4f), "Jungle raaz rakhta hai, Sheru.");
            Add("rukiya", "Rukiya", "Street dancer. Dance battles & festivals.", NpcRole.Repeatable,
                new Color(1f, 0.65f, 0.4f), "Beat pakdo, step sikhao!");
            Add("havaldar_singh", "Havaldar Singh", "Traffic duty gone funny. Comedy chases.", NpcRole.Repeatable,
                new Color(0.5f, 0.65f, 0.9f), "License... o nahi, bas mazaa karo.");
            Add("chef_baburao", "Chef Baburao", "Cooking mini-game master.", NpcRole.Repeatable,
                new Color(0.95f, 0.8f, 0.5f), "Tadka lagana seekho pehle!");
            Add("pilot_amrita", "Pilot Amrita", "Skydiving & stunts instructor.", NpcRole.Side,
                new Color(0.6f, 0.9f, 0.95f), "Parachute check, dil check!");
            Add("don_vikram", "Vikram (Black Panther)", "Syndicate underboss. Boss fights.", NpcRole.Boss,
                new Color(0.25f, 0.2f, 0.3f), "Sheru... aakhri baar mil rahe ho.");
            Add("toto", "Toto", "Kid informant. Finds things in lanes.", NpcRole.Repeatable,
                new Color(0.85f, 0.75f, 0.6f), "Bhaiya, ek secret pata chala!");
            Add("hadhad", "Hadhad", "Bazaar mechanic. Weird gadget repairs.", NpcRole.Vendor,
                new Color(0.75f, 0.75f, 0.7f), "Dhakkan khula hai, kya karna hai?");
            Add("queen_beauty", "Queen Beauty", "Salon owner. Avatar styling discounts.", NpcRole.Vendor,
                new Color(1f, 0.6f, 0.85f), "Style update karein, Sheru?");
            return d;
        }
    }
}
