using UnityEngine;

namespace Script.ManagerGame
{
    public enum ItemType
    {
        HealthPotion,
        PowerPotion,
    }

    public enum UpgradeType
    {
        MaxHealth,
        Damage,
        Cooldown,
        Luck,
    }

    // Coins and items the player carries. Static, so it survives scene loads (next level, checkpoint respawn).
    // Saved with the level by ExperienceManager, restored by Continue, emptied by a new game.
    public static class Inventory
    {
        public struct ItemInfo
        {
            public string Name;
            public string Description;
            public int Price;
            public Keys.Act UseKey; // the key itself can be changed in Controls
        }

        // Indexed by ItemType.
        public static readonly ItemInfo[] Items =
        {
            new ItemInfo { Name = "Health Potion", Description = "+50 HP", Price = 30, UseKey = Keys.Act.HealthPotion },
            new ItemInfo { Name = "Power Potion", Description = "Damage x2 for 10 s", Price = 50, UseKey = Keys.Act.PowerPotion },
        };

        public static int Coins { get; private set; }
        private static readonly int[] counts = new int[Items.Length];

        public static int Count(ItemType item) => counts[(int)item];

        // Of each item. Without it the coins of one treasure bought a boss fight's worth of healing.
        public const int MaxCarried = 5;

        // Permanent upgrades: kept for the whole run (and in the save), lost only on a new game.
        public struct UpgradeInfo
        {
            public string Name;
            public string Description;
            public int BasePrice;
        }

        // Indexed by UpgradeType.
        public static readonly UpgradeInfo[] Upgrades =
        {
            new UpgradeInfo { Name = "Vitality", Description = "+20 max HP per level", BasePrice = 40 },
            new UpgradeInfo { Name = "Strength", Description = "+15% damage per level", BasePrice = 60 },
            new UpgradeInfo { Name = "Haste", Description = "-10% skill cooldown per level", BasePrice = 50 },
            new UpgradeInfo { Name = "Luck", Description = "+5% crit chance per level", BasePrice = 50 },
        };

        // Hearts found in World_1 (WorldPickup), on top of the Vitality upgrade.
        public const int HealthPerHeart = 20;
        public static int Hearts { get; private set; }
        public static void AddHeart() => Hearts++;

        public const int MaxUpgradeLevel = 5;
        public const int HealthPerUpgrade = 20;
        private static readonly int[] upgradeLevels = new int[Upgrades.Length];

        public static int UpgradeLevel(UpgradeType upgrade) => upgradeLevels[(int)upgrade];
        // Base price x 1, 3, 6, 10, 15: Vitality costs 40, 120, 240, 400, 600. All four to the top is 7000 coins;
        // World_1 holds about 12000 (at "one base price more each level" everything was bought by the middle of it).
        public static int UpgradePrice(UpgradeType upgrade)
        {
            int next = UpgradeLevel(upgrade) + 1;
            return Upgrades[(int)upgrade].BasePrice * next * (next + 1) / 2;
        }
        public static float DamageScale => 1f + 0.15f * UpgradeLevel(UpgradeType.Damage);
        public static float CooldownScale => 1f - 0.1f * UpgradeLevel(UpgradeType.Cooldown);
        // 10% to start, 35% at Luck 5. A critical hit does double damage.
        public static float CritChance => 0.1f + 0.05f * UpgradeLevel(UpgradeType.Luck);

        // False (and nothing spent) when maxed or the player can't afford it.
        public static bool BuyUpgrade(UpgradeType upgrade)
        {
            int price = UpgradePrice(upgrade);
            if (UpgradeLevel(upgrade) >= MaxUpgradeLevel || Coins < price)
            {
                return false;
            }

            Coins -= price;
            upgradeLevels[(int)upgrade]++;
            return true;
        }

        // earned: false for coins that were the player's already (the pile dropped at death): the Pact of Gold must not double those.
        public static void AddCoins(int amount, bool earned = true)
        {
            if (amount > 0) Coins += amount * (earned ? Script.World.Pacts.CoinScale : 1);
        }

        // False (and nothing spent) when the player can't afford it.
        public static bool Spend(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        public static bool Buy(ItemType item)
        {
            int price = Items[(int)item].Price;
            if (Coins < price || Count(item) >= MaxCarried)
            {
                return false;
            }

            Coins -= price;
            counts[(int)item]++;
            return true;
        }

        // False when there is none left.
        public static bool TakeOne(ItemType item)
        {
            if (counts[(int)item] <= 0)
            {
                return false;
            }

            counts[(int)item]--;
            return true;
        }

        public static void Reset()
        {
            Coins = 0;
            Hearts = 0;
            System.Array.Clear(counts, 0, counts.Length);
            System.Array.Clear(upgradeLevels, 0, upgradeLevels.Length);
            Charms.Reset();
            Moves.Reset();
            Script.World.Pacts.Reset();
        }

        // prefix: which save (see ExperienceManager.SaveStats).
        public static void Save(string prefix)
        {
            PlayerPrefs.SetInt(prefix + "coins", Coins);
            PlayerPrefs.SetInt(prefix + "hearts", Hearts);
            for (int i = 0; i < counts.Length; i++) PlayerPrefs.SetInt(prefix + "item." + i, counts[i]);
            for (int i = 0; i < upgradeLevels.Length; i++) PlayerPrefs.SetInt(prefix + "upgrade." + i, upgradeLevels[i]);
            Charms.Save(prefix);
            Moves.Save(prefix);
            Script.World.Pacts.Save(prefix);
            Difficulty.Save(prefix);
        }

        public static void Load(string prefix)
        {
            Coins = PlayerPrefs.GetInt(prefix + "coins", 0);
            Hearts = PlayerPrefs.GetInt(prefix + "hearts", 0);
            for (int i = 0; i < counts.Length; i++) counts[i] = PlayerPrefs.GetInt(prefix + "item." + i, 0);
            for (int i = 0; i < upgradeLevels.Length; i++)
                upgradeLevels[i] = Mathf.Clamp(PlayerPrefs.GetInt(prefix + "upgrade." + i, 0), 0, MaxUpgradeLevel);
            Charms.Load(prefix);
            Moves.Load(prefix);
            Script.World.Pacts.Load(prefix);
            Difficulty.Load(prefix);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset(); // static values would otherwise carry over between Play sessions in the Editor
        }
    }
}
