using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // The villagers' requests in World_1. Everything is worked out from the world save (Checkpoint's list of what is gone:
    // dead enemies, broken walls, picked-up relics), so going back to an earlier save turns quests back with it.
    public static class Quests
    {
        public enum Kind { None, Slimes, HiddenWalls, Relics, Seals, Brother, Pup, Letter, Hermit, Soul } // new ones at the end: scenes keep the number

        public const int LetterReward = 400;
        public static bool Flagged(string name) => IsSet(name); // QuestShown

        // The three seals of the Sealed Gate (SceneGate), each behind a puzzle (PuzzleLock); picked up like any WorldPickup.
        public const int SealCount = 3;
        public static int SealsFound => Checkpoint.CountRemoved(WorldSave.SceneName + "/Seal - ");
        private static bool HasSeal(string name) => Checkpoint.CountRemoved(WorldSave.SceneName + "/Seal - " + name + "/") > 0;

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
                        return new[] { "All three hidden nooks! My grandmother's stories were true.", Gold + "Quest done: +" + WallReward * Pacts.CoinScale + " coins</color>" };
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
                    return new[] { "Ooh, " + (carried == 1 ? "a relic" : carried + " relics") + "! Here, take these coins.", Gold + "Sold: +" + carried * RelicPrice * Pacts.CoinScale + " coins   (found " + found + " / " + RelicCount + ")</color>" };
                }
                case Kind.Seals:
                {
                    int found = SealsFound;
                    if (found >= SealCount)
                        return new[] { "All three seals... I can feel the gate wake. Whatever waits beneath, it has waited a long time.", Gold + "Quest done: the Sealed Gate is open</color>" };
                    var pages = new System.Collections.Generic.List<string>();
                    if (!IsSet("seals.accepted"))
                    {
                        Set("seals.accepted");
                        pages.Add("Three seals hold this gate shut. They were hidden where only a patient mind would find them.");
                    }
                    if (!HasSeal("Embers")) pages.Add("The first sleeps above the old shaft, where three flames must burn as one.");
                    if (!HasSeal("Echoes")) pages.Add("The second lies under the crystal cavern. Strike its stones in the order the flames remember.");
                    if (!HasSeal("Stone")) pages.Add("The third is under the village cellars, behind a hatch only the echoes can open. Stone is heavier than you. Time is faster.");
                    pages.Add(Gold + "Quest: find the seals   " + found + " / " + SealCount + "</color>");
                    return pages.ToArray();
                }
                // The Grey Mother's pup: lost in the dungeon (Kind.Pup, who goes home once found: QuestShown).
                case Kind.Brother:
                {
                    if (IsSet("pup.home")) return new[] { "He sleeps by the fire now. I will not forget this, wanderer." };
                    if (IsSet("pup.found"))
                    {
                        Set("pup.home");
                        Inventory.AddHeart();
                        if (PlayerHealth.instance != null) PlayerHealth.instance.AddMaxHealth(Inventory.HealthPerHeart);
                        WorldSave.Save();
                        return new[] { "He came running down the road! You found my pup!", Gold + "Quest done: Heart, +" + Inventory.HealthPerHeart + " max HP</color>" };
                    }
                    Set("pup.accepted");
                    return new[] { "My pup chased a rat down into the dungeon and never came back.", "Please. If you go that deep, look for him.", Gold + "Quest: find the lost pup</color>" };
                }
                case Kind.Pup:
                {
                    if (IsSet("pup.found")) return new[] { "I am going home! Tell mother!" };
                    Set("pup.found");
                    WorldSave.Save();
                    return new[] { "I ran after a rat and the big door fell shut behind me.", "You know the way out? Then I am going home!", Gold + "Found: the lost pup. His mother waits in the village</color>" };
                }
                // The Old Scribe's letter to his brother, the hermit on the summit.
                case Kind.Letter:
                {
                    if (IsSet("letter.done")) return new[] { "So the old fool still lives. Good." };
                    if (IsSet("letter.read"))
                    {
                        Set("letter.done");
                        Inventory.AddCoins(LetterReward);
                        WorldSave.Save();
                        return new[] { "He read it? And he is sorry? Ha! Thirty years too late.", Gold + "Quest done: +" + LetterReward * Pacts.CoinScale + " coins</color>" };
                    }
                    Set("letter.accepted");
                    return new[] { "A hermit lives on the summit. He was my brother, before he signed.", "Carry this letter up to him. I am too old for the climb.", Gold + "Quest: take the letter to the summit</color>" };
                }
                case Kind.Hermit:
                {
                    if (IsSet("letter.read")) return new[] { "Tell my brother I am sorry." };
                    if (!IsSet("letter.accepted")) return new[] { "Leave me to the wind, stranger." };
                    Set("letter.read");
                    WorldSave.Save();
                    return new[] { "A letter... from the village. I know this hand.", "I signed at an altar once. The gift was real. So was the price.", "Read every line before you bleed on it.", Gold + "Delivered: the letter. The Old Scribe waits in the village</color>" };
                }
                // Before the Broodmother: someone who signed everything, and what they think of the player's contracts.
                case Kind.Soul:
                {
                    if (Pacts.Count > 0) return new[] { "I can smell his ink on you.", "He collects at the throne. He always collects." };
                    if (IsSet("soul.blessed")) return new[] { "Go on. Owe him nothing." };
                    Set("soul.blessed");
                    Inventory.AddHeart();
                    if (PlayerHealth.instance != null) PlayerHealth.instance.AddMaxHealth(Inventory.HealthPerHeart);
                    WorldSave.Save();
                    return new[] { "You came this far and signed nothing?", "Then take what is left of me. He has no use for it.", Gold + "Gift: Heart, +" + Inventory.HealthPerHeart + " max HP</color>" };
                }
            }
            return new string[0];
        }

        private static bool IsSet(string name) => Checkpoint.WasKilled(Flag + name);
        private static void Set(string name) => Checkpoint.RecordKill(Flag + name);
    }
}
