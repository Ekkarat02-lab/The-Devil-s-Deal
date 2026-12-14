using UnityEngine;

namespace Script.ManagerGame
{
    public enum ItemType
    {
        HealthPotion,
        PowerPotion,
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
            public KeyCode UseKey;
        }

        // Indexed by ItemType.
        public static readonly ItemInfo[] Items =
        {
            new ItemInfo { Name = "Health Potion", Description = "+50 HP", Price = 30, UseKey = KeyCode.Q },
            new ItemInfo { Name = "Power Potion", Description = "Damage x2 for 10 s", Price = 50, UseKey = KeyCode.R },
        };

        public static int Coins { get; private set; }
        private static readonly int[] counts = new int[Items.Length];

        public static int Count(ItemType item) => counts[(int)item];

        public static void AddCoins(int amount)
        {
            if (amount > 0) Coins += amount;
        }

        // False (and nothing spent) when the player can't afford it.
        public static bool Buy(ItemType item)
        {
            int price = Items[(int)item].Price;
            if (Coins < price)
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
            System.Array.Clear(counts, 0, counts.Length);
        }

        private const string CoinsKey = "save.coins";
        private static string ItemKey(int index) => "save.item." + index;

        public static void Save()
        {
            PlayerPrefs.SetInt(CoinsKey, Coins);
            for (int i = 0; i < counts.Length; i++) PlayerPrefs.SetInt(ItemKey(i), counts[i]);
        }

        public static void Load()
        {
            Coins = PlayerPrefs.GetInt(CoinsKey, 0);
            for (int i = 0; i < counts.Length; i++) counts[i] = PlayerPrefs.GetInt(ItemKey(i), 0);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset(); // static values would otherwise carry over between Play sessions in the Editor
        }
    }
}
