using UnityEngine;

namespace Script.ManagerGame
{
    public enum MoveType
    {
        RisingSlash,
        ChargedSlash,
        GroundSlam,
    }

    // Attack moves learned from scrolls in the world (WorldPickup), done by Attack. Unlike charms they are never taken
    // off and belong to one save: a new game starts without them. Saved with Inventory, which calls this.
    public static class Moves
    {
        // Indexed by MoveType.
        public static readonly string[] Names = { "Rising Slash", "Charged Slash", "Ground Slam" };

        // One bit per MoveType.
        private static int learned;

        public static bool Knows(MoveType move) => (learned & 1 << (int)move) != 0;
        public static void Learn(MoveType move) => learned |= 1 << (int)move;

        // Boss Fight: every move, for this visit only (not saved).
        public static void UnlockAll() => learned = (1 << Names.Length) - 1;
        public static void Reset() => learned = 0;
        public static void Save(string prefix) => PlayerPrefs.SetInt(prefix + "moves", learned);
        public static void Load(string prefix) => learned = PlayerPrefs.GetInt(prefix + "moves", 0);

        // Shown when the scroll is picked up, with the keys as they are bound now.
        public static string How(MoveType move) => move switch
        {
            MoveType.RisingSlash => "Hold " + Keys.Name(Keys.Act.Down) + " and press " + Keys.Name(Keys.Act.Slash) + " on the ground: a leaping cut upward",
            MoveType.ChargedSlash => "Keep " + Keys.Name(Keys.Act.Slash) + " held until you glow, then let go: a huge slash",
            _ => "In the air, hold " + Keys.Name(Keys.Act.Down) + " and press " + Keys.Name(Keys.Act.HeavySlash) + ": drop and strike both sides",
        };
    }
}
