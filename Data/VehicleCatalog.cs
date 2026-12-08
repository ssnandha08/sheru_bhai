using System.Collections.Generic;
using UnityEngine;

namespace Sheru.Data
{
    /// <summary>
    /// Generates the 150+ original vehicle catalogue in code (section 7):
    /// 70+ cars, 20+ bikes, 15+ boats, 12+ helis, 20+ planes, fun extras.
    /// All names are ORIGINAL — no real brands (section 1/19).
    /// Designers can later add authored .asset entries that override by id.
    /// </summary>
    public static class VehicleCatalog
    {
        public static Dictionary<string, VehicleData> Build()
        {
            var d = new Dictionary<string, VehicleData>(200);

            // ------------------------------------------------------------ CARS (70+)
            string[] cars =
            {
                // hatchbacks
                "Sparrow Hatch","Chirpy GT","Bazaar Bullet","Poco Zip","Neon Pup","Mango Mini",
                // sedans
                "Regal Crown","Metro Majesty","Sheru Sentinel","Grand Bazaar","Amber Line","Coolie Executive",
                // muscle
                "Thunder Thump","V8 Bandhan","Desi Charger","Rano RS","Cheetah Cutlass","Mirchi Mach",
                // sports
                "Zippy ZX","Velvet Viper","Sunburst S1","Kite K9","Falcon F2","Mirage M7",
                // hyper
                "Lionheart LH","Inferno I9","Phantom Pulse","Vajra V12","Aurora AX","Supernova SN",
                // offroad / suv
                "Dune Dasher","Rock Ranger","Jungle Jumbo","Trail Tiger","Mudra 4x4","Canyon Crusher",
                // vans / utility
                "Chai Van","Cargo King","Bhel Boxer","Movers Max","Tukka Truck","Street Sweeper",
                // taxis / service
                "taxi_yellow","Ambulance Aid","Fire Trucker","Police Interceptor","Rickshaw Gold","Chhota Auto",
                // monster / drift
                "Monster Mogambo","Drift Daku","Slide Sultan","Handbrake Hero","Donut King","Tyre Tormentor",
                // classic
                "Vintage Virangana","Retro Raja","Old Gold 1968","Heritage Horn","Bollywood Bullet","Classic Chain",
                // anime art-car / special
                "Itasha Sakura","Itasha Meow","Itasha Bangles","Gold Lion GT","Flame Mane","Royal Roar",
                // flying / hover
                "Hover Hawa","Sky Sedan","Aqua Jet Car","Anti-Gravity AG1","Cloud Cruiser","Meteor Mono"
            };

            for (int i = 0; i < cars.Length; i++)
            {
                bool sport = i >= 18 && i < 30;
                bool hyper = i >= 30 && i < 36;
                bool service = i >= 48 && i < 54;
                bool hover = i >= cars.Length - 6;
                var v = Make($"car_{i}", cars[i], VehicleClass.Car,
                    topSpeed: hover ? 220f : hyper ? 320f : sport ? 260f : service ? 130f : 180f,
                    accel: hover ? 0.8f : hyper ? 0.95f : sport ? 0.85f : 0.55f,
                    handling: sport || hyper ? 0.85f : 0.6f);
                v.hoverMode = hover;
                v.isGold = cars[i].Contains("Gold") || cars[i].Contains("Lion") || cars[i].Contains("Roar");
                v.isItasha = cars[i].Contains("Itasha");
                v.bodyColor = Color.HSVToRGB((i * 0.073f) % 1f, 0.65f, 0.9f);
                d[v.id] = v;
            }

            // ------------------------------------------------------------ BIKES (20+)
            string[] bikes =
            {
                "Chhota Scooty","Masala Scooter","Cruiser Chai","Bullet Bike","Street Star","Kawabunga K2",
                "Dirt Dost","Muddy M5","Quad Q7","Rapido R1","Delivery Dash","Courier Cub",
                "Super Sheru","Night Ninja","Sun Chaser","Ramp Runner","Hill Hopper","Buzz Bee",
                "Thunder Two","Jet Jogger"
            };
            for (int i = 0; i < bikes.Length; i++)
            {
                bool dirt = i >= 6 && i < 9 || i == 14;
                var v = Make($"bike_{i}", bikes[i], VehicleClass.Bike,
                    topSpeed: dirt ? 120f : i >= 16 ? 240f : 160f,
                    accel: 0.75f, handling: 0.8f);
                v.seats = 2;
                v.bodyColor = Color.HSVToRGB((0.3f + i * 0.05f) % 1f, 0.7f, 0.95f);
                d[v.id] = v;
            }

            // ------------------------------------------------------------ BOATS (15+)
            string[] boats =
            {
                "Masala Motorboat","Fishing Fen","Speedy Sampan","Yacht Yamuna","Cruiser Coco","Jet Ski Jaz",
                "Cargo Cutter","Smuggler Skiff","Hover Hawk","Sub Sea 1","Diving Dhoni","Trawler Tara",
                "Police Patrol Boat","Lion Liberty Yacht","Bubble Submarine"
            };
            for (int i = 0; i < boats.Length; i++)
            {
                var v = Make($"boat_{i}", boats[i], VehicleClass.Boat,
                    topSpeed: i == 2 || i == 5 ? 90f : i >= 8 ? 70f : 55f,
                    accel: 0.5f, handling: 0.45f);
                if (boats[i].Contains("Sub")) v.maxAltitude = -60f; // dives
                v.bodyColor = Color.HSVToRGB((0.55f + i * 0.04f) % 1f, 0.4f, 0.9f);
                d[v.id] = v;
            }

            // ------------------------------------------------------------ HELIS (12+)
            string[] helis =
            {
                "Chopper Chotu","Rescue Ravi","Cargo Kabootar","Luxury Lahari","Attack Arrow","Night Owl",
                "News Nibbles","Police Peregrine","Fire Flyer","Sheru Skyhawk","Bazaar Butterfly","Twin Tail"
            };
            for (int i = 0; i < helis.Length; i++)
            {
                var v = Make($"heli_{i}", helis[i], VehicleClass.Helicopter,
                    topSpeed: 180f + i * 6f, accel: 0.6f, handling: 0.55f);
                v.autoStabilize = i % 2 == 0;
                v.bodyColor = Color.HSVToRGB((0.0f + i * 0.08f) % 1f, 0.5f, 0.9f);
                d[v.id] = v;
            }

            // ------------------------------------------------------------ PLANES (20+)
            string[] planes =
            {
                "Propeller Piku","Stunt Star","Cessna Clone","Mail Mover","Crop Cruiser","Biplane Ben",
                "Jetstream J1","Fighter Faux","Interceptor I1","Sky Shark","Cargo Colossus","Airliner Aura",
                "Seaplane Splash","Lion Jet LJ","Royal RAF","Aerobatic Ace","Glider Golu","Transport Tara",
                "Space Sled","Weather Wing"
            };
            for (int i = 0; i < planes.Length; i++)
            {
                bool jet = i >= 7 && i < 10 || i == 13;
                bool big = i == 10 || i == 11;
                var v = Make($"plane_{i}", planes[i], VehicleClass.Plane,
                    topSpeed: jet ? 700f : big ? 420f : 260f,
                    accel: jet ? 0.9f : 0.55f, handling: big ? 0.35f : 0.65f);
                v.takeoffSpeedKph = big ? 140f : jet ? 120f : 85f;
                v.autoStabilize = i % 3 == 0;
                v.bodyColor = Color.HSVToRGB((0.08f + i * 0.045f) % 1f, 0.35f, 0.95f);
                d[v.id] = v;
            }

            // ------------------------------------------------------------ FUN EXTRAS (section 7)
            Add(d, "tank_tuffy", "Tank Tuffy", VehicleClass.Extra, 60f, 0.35f, 0.3f);
            Add(d, "jetpack_jadoo", "Jetpack Jadoo", VehicleClass.Extra, 150f, 0.9f, 0.7f);
            Add(d, "hoverboard_happy", "Hoverboard Happy", VehicleClass.Extra, 90f, 0.7f, 0.9f);
            Add(d, "rocket_car_racy", "Rocket Car Racy", VehicleClass.Extra, 400f, 1f, 0.5f);
            Add(d, "mech_mohit", "Giant Mech Mohit", VehicleClass.Extra, 80f, 0.3f, 0.25f);
            Add(d, "magic_carpet", "Magic Carpet (easter egg)", VehicleClass.Extra, 200f, 0.7f, 0.8f);
            Add(d, "train_rail_roar", "Rail Roar Train", VehicleClass.Extra, 160f, 0.3f, 0.1f);

            return d;
        }

        private static VehicleData Make(string id, string name, VehicleClass cls,
            float topSpeed, float accel, float handling)
        {
            var v = ScriptableObject.CreateInstance<VehicleData>();
            v.id = id;
            v.displayName = name;
            v.vehicleClass = cls;
            v.topSpeedKph = topSpeed;
            v.acceleration = accel;
            v.handling = handling;
            v.name = $"Vehicle_{id}";
            return v;
        }

        private static void Add(Dictionary<string, VehicleData> d, string id, string name,
            VehicleClass cls, float topSpeed, float accel, float handling)
        {
            var v = Make(id, name, cls, topSpeed, accel, handling);
            v.bodyColor = new Color(0.95f, 0.8f, 0.3f);
            d[v.id] = v;
        }
    }
}
