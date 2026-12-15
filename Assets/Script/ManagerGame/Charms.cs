using UnityEngine;

namespace Script.ManagerGame
{
    public enum CharmType
    {
        LongBlade,
        SpringBoots,
        IronSkin,
        Bloodthirst,
    }

    // Charms found in World_1 (WorldPickup) and the two being worn (CharmMenu). Static and saved like Inventory, which calls this.
    public static class Charms
    {
        public const int Slots = 2;

        // Indexed by CharmType.
        public static readonly (string Name, string Description)[] All =
        {
            ("Long Blade", "Slashes are 40% larger"),
            ("Spring Boots", "Bounce much higher off enemies"),
            ("Iron Skin", "Safe for longer after being hurt"),
            ("Bloodthirst", "+10 HP for every kill"),
        };

        // What each one does, next to its description.
        public static float SlashScale => IsWorn(CharmType.LongBlade) ? 1.4f : 1f;
        public static float BounceScale => IsWorn(CharmType.SpringBoots) ? 1.35f : 1f;
        public static float SafeTimeScale => IsWorn(CharmType.IronSkin) ? 1.75f : 1f;
        public static int HealPerKill => IsWorn(CharmType.Bloodthirst) ? 10 : 0;

        // One bit per CharmType.
        private static int found;
        private static int worn;

        public static bool IsFound(CharmType charm) => (found & 1 << (int)charm) != 0;
        public static bool IsWorn(CharmType charm) => (worn & 1 << (int)charm) != 0;
        public static bool SlotFree => WornCount < Slots;

        public static int WornCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < All.Length; i++) if (IsWorn((CharmType)i)) count++;
                return count;
            }
        }

        // Worn at once while there is room, so the player feels what it does.
        public static void Find(CharmType charm)
        {
            found |= 1 << (int)charm;
            if (SlotFree) worn |= 1 << (int)charm;
        }

        public static void Toggle(CharmType charm)
        {
            if (IsWorn(charm)) worn &= ~(1 << (int)charm);
            else if (IsFound(charm) && SlotFree) worn |= 1 << (int)charm;
        }

        public static void Reset() => found = worn = 0;

        public static void Save(string prefix)
        {
            PlayerPrefs.SetInt(prefix + "charms.found", found);
            PlayerPrefs.SetInt(prefix + "charms.worn", worn);
        }

        public static void Load(string prefix)
        {
            found = PlayerPrefs.GetInt(prefix + "charms.found", 0);
            worn = PlayerPrefs.GetInt(prefix + "charms.worn", 0) & found;
        }
    }
}
