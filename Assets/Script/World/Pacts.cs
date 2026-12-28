using Script.ManagerGame;
using UnityEngine;

namespace Script.World
{
    // The devil's contracts, signed at a DevilAltar: a gift and its price, both for the rest of the run.
    // Static and saved like the charms (Inventory calls Reset, Save and Load), so they hold in every world.
    public static class Pacts
    {
        public enum Kind { Blood, Gold, Hunger, Wings }

        // Indexed by Kind.
        public static readonly (string Name, string Gift, string Price)[] All =
        {
            ("Pact of Blood", "Your blade strikes 35% harder", "Every wound is 30% deeper"),
            ("Pact of Gold", "Every coin counts twice", "Healing with focus takes twice as long"),
            ("Pact of Hunger", "+8 HP for every kill", "Only half as long safe after being hurt"),
            ("Pact of Wings", "One more jump in the air", "Falls hurt twice as much"),
        };

        private static int signed; // one bit per Kind

        public static bool Has(Kind pact) => (signed & 1 << (int)pact) != 0;

        public static int Count
        {
            get
            {
                int count = 0;
                for (int i = 0; i < All.Length; i++) if (Has((Kind)i)) count++;
                return count;
            }
        }

        public static void Sign(Kind pact) => signed |= 1 << (int)pact;

        public static float Damage => Has(Kind.Blood) ? 1.35f : 1f;
        public static float DamageTaken => Has(Kind.Blood) ? 1.3f : 1f;
        public static int CoinScale => Has(Kind.Gold) ? 2 : 1;
        public static float FocusTime => Has(Kind.Gold) ? 2f : 1f;
        public static int HealPerKill => Has(Kind.Hunger) ? 8 : 0;
        public static float SafeTime => Has(Kind.Hunger) ? 0.5f : 1f;
        public static int ExtraJumps => Has(Kind.Wings) ? 1 : 0;
        public static float FallDamage => Has(Kind.Wings) ? 2f : 1f;

        // What the end screen says of the soul that made it through.
        public static string Verdict => Count == 0 ? "You owe the devil nothing" : Count < All.Length ? "Part of your soul is his" : "Your soul is his";

        public static void Reset() => signed = 0;
        public static void Save(string prefix) => SaveData.SetInt(prefix + "pacts", signed);
        public static void Load(string prefix) => signed = SaveData.GetInt(prefix + "pacts", 0);
    }
}
