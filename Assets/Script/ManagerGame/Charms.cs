using UnityEngine;

namespace Script.ManagerGame
{
    public enum CharmType
    {
        LongBlade,
        SpringBoots,
        IronSkin,
        Bloodthirst,
        QuickFocus,
        MirrorBlade,
        Fury,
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
            ("Quick Focus", "Heal with F in half the time"),
            ("Mirror Blade", "Slashed shots fly back at enemies"),
            ("Fury", "+50% damage at 30% HP or less"),
        };

        public static int FuryPrice => (int)Online.Number("charm_Fury_price", 600f);

        // Shown in the charm menu until it is found.
        public static string Hint(CharmType charm) => charm switch
        {
            CharmType.QuickFocus => "Defeat the Devil to earn it",
            CharmType.MirrorBlade => "Defeat the Guardian to earn it",
            CharmType.Fury => "Sold in the shop",
            _ => "Hidden somewhere in the world",
        };

        // What each one does, next to its description.
        public static float SlashScale => IsWorn(CharmType.LongBlade) ? 1.4f : 1f;
        public static float BounceScale => IsWorn(CharmType.SpringBoots) ? 1.35f : 1f;
        public static float SafeTimeScale => (IsWorn(CharmType.IronSkin) ? 1.75f : 1f) * Script.World.Pacts.SafeTime;
        public static int HealPerKill => (IsWorn(CharmType.Bloodthirst) ? 10 : 0) + Script.World.Pacts.HealPerKill;
        public static float FocusTimeScale => (IsWorn(CharmType.QuickFocus) ? 0.5f : 1f) * Script.World.Pacts.FocusTime;
        public static bool ReflectsShots => IsWorn(CharmType.MirrorBlade);

        public static float DamageScale
        {
            get
            {
                Script.Player.PlayerHealth player = Script.Player.PlayerHealth.instance;
                return (IsWorn(CharmType.Fury) && player != null && player.CurrentHealth <= player.MaxHealth * 0.3f ? 1.5f : 1f) * Script.World.Pacts.Damage;
            }
        }

        // One bit per CharmType.
        private static int found;
        private static int worn;

        // Kept apart from every save: a charm found once is there in every new game, and the loadout is what
        // the player chose to start with (GameSetup).
        private const string CollectionKey = "charms.collection";
        private const string LoadoutKey = "charms.loadout";
        private static int Collection => SaveData.GetInt(CollectionKey, 0);

        public static int CollectedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < All.Length; i++) if ((Collection & 1 << i) != 0) count++;
                return count;
            }
        }

        public static void SaveLoadout()
        {
            SaveData.SetInt(LoadoutKey, worn);
            SaveData.Save();
        }

        // Boss Fight: every charm to choose from, for this visit only (not saved; Reset puts the collection back).
        public static void UnlockAll() => found = (1 << All.Length) - 1;
        public static int WornBits => worn;
        public static void Wear(int bits) => worn = bits & found;

        public static void WearLoadout() => worn = SaveData.GetInt(LoadoutKey, 0) & found;

        private static void Collect(int bits)
        {
            if ((Collection | bits) == Collection) return;
            SaveData.SetInt(CollectionKey, Collection | bits);
            SaveData.Save();
        }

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
            Collect(found);
            if (SlotFree) worn |= 1 << (int)charm;
        }

        public static void Toggle(CharmType charm)
        {
            if (IsWorn(charm)) worn &= ~(1 << (int)charm);
            else if (IsFound(charm) && SlotFree) worn |= 1 << (int)charm;
        }

        // A new game: everything ever collected, wearing the chosen loadout.
        public static void Reset()
        {
            found = Collection;
            WearLoadout();
        }

        public static void Save(string prefix)
        {
            SaveData.SetInt(prefix + "charms.found", found);
            SaveData.SetInt(prefix + "charms.worn", worn);
        }

        public static void Load(string prefix)
        {
            found = SaveData.GetInt(prefix + "charms.found", 0);
            Collect(found); // saves from before the collection
            found |= Collection;
            worn = SaveData.GetInt(prefix + "charms.worn", 0) & found;
        }
    }
}
