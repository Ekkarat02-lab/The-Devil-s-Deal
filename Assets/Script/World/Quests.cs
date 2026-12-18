using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // The villagers' requests in World_1. Everything is worked out from the world save (Checkpoint's list of what is gone:
    // dead enemies, broken walls, picked-up relics), so going back to an earlier save turns quests back with it.
    public static class Quests
    {
        public enum Kind { None, Slimes, HiddenWalls, Relics }

        public const int SlimeGoal = 10;
        public const int WallGoal = 3;
        public const int RelicCount = 5;
        public const int RelicPrice = 150;
        public const int WallReward = 600;

        private const string Flag = WorldSave.SceneName + "/quest/";
        private const string Gold = "<color=#ffd36b>";

        // Villager, when a talk starts: the pages to add after its usual lines. Rewards are handed out here.
        public static string[] Talk(Kind kind)
        {
            switch (kind)
            {
                case Kind.Slimes:
                {
                    int count = Mathf.Min(Checkpoint.CountRemoved(WorldSave.SceneName + "/Slime"), SlimeGoal);
                    if (IsSet("slimes.done")) return new[] { "The hollows are quiet again. Rest when you can." };
                    if (count >= SlimeGoal)
                    {
                        Set("slimes.done");
                        Inventory.AddHeart();
                        if (PlayerHealth.instance != null) PlayerHealth.instance.AddMaxHealth(Inventory.HealthPerHeart);
                        WorldSave.Save();
                        return new[] { "Ten of them! You did what these old legs no longer can.", Gold + "Quest done: Heart, +" + Inventory.HealthPerHeart + " max HP</color>" };
                    }
                    bool first = !IsSet("slimes.accepted");
                    Set("slimes.accepted");
                    return new[] { first ? "Slimes have grown bold in the hollows. Defeat ten of them and my old heart is yours." : "There are still slimes about.", Gold + "Quest: defeat Slimes   " + count + " / " + SlimeGoal + "</color>" };
                }
                case Kind.HiddenWalls:
                {
                    int count = Checkpoint.CountRemoved(WorldSave.SceneName + "/Breakable Wall/");
                    if (IsSet("walls.done")) return new[] { "You found every hollow wall. I knew they were there!" };
                    if (count >= WallGoal)
                    {
                        Set("walls.done");
                        Inventory.AddCoins(WallReward);
                        WorldSave.Save();
                        return new[] { "All three hidden nooks! My grandmother's stories were true.", Gold + "Quest done: +" + WallReward + " coins</color>" };
                    }
                    Set("walls.accepted");
                    return new[] { "Some walls in this world are hollow. Look where a room ends under a shelf, and strike.", Gold + "Quest: find hidden nooks   " + count + " / " + WallGoal + "</color>" };
                }
                case Kind.Relics:
                {
                    int found = Checkpoint.CountRemoved(WorldSave.SceneName + "/Pickup - Old Relic/");
                    int sold = Checkpoint.CountRemoved(Flag + "relic.sold.");
                    int carried = found - sold;
                    if (carried <= 0)
                        return new[] { found >= RelicCount ? "That was every relic there is. Pleasure doing business!" : "Old relics lie in deep, hidden places. I pay " + RelicPrice + " coins for each.", Gold + "Relics found   " + found + " / " + RelicCount + "</color>" };
                    for (int i = sold; i < found; i++) Set("relic.sold." + i);
                    Inventory.AddCoins(carried * RelicPrice);
                    WorldSave.Save();
                    return new[] { "Ooh, " + (carried == 1 ? "a relic" : carried + " relics") + "! Here, take these coins.", Gold + "Sold: +" + carried * RelicPrice + " coins   (found " + found + " / " + RelicCount + ")</color>" };
                }
            }
            return new string[0];
        }

        private static bool IsSet(string name) => Checkpoint.WasKilled(Flag + name);
        private static void Set(string name) => Checkpoint.RecordKill(Flag + name);
    }
}
