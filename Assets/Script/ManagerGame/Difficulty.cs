using UnityEngine;

namespace Script.ManagerGame
{
    public enum Mode
    {
        Easy,
        Normal,
        Hard,
        Hell,
        Impossible,
    }

    // Chosen before a new game (GameSetup) and saved with the run (Inventory), so Continue keeps the mode it was started in.
    public static class Difficulty
    {
        // Indexed by Mode.
        public static readonly (string Name, string Description)[] All =
        {
            ("Easy", "Enemies have 30% less health and hit half as hard"),
            ("Normal", "The game as it was made"),
            ("Hard", "Enemies have 40% more health and hit 1.5x as hard"),
            ("Hell", "Enemies have double health and hit twice as hard. Bosses attack faster"),
            ("Impossible", "One hit kills you and nothing heals. Enemies have triple health. Nobody wins this"),
        };

        private static readonly float[] EnemyHealths = { 0.7f, 1f, 1.4f, 2f, 3f };
        private static readonly float[] DamagesTaken = { 0.5f, 1f, 1.5f, 2f, 1f };
        private static readonly float[] BossPaces = { 1.15f, 1f, 0.9f, 0.8f, 0.7f }; // warnings and pauses are this much as long

        public static Mode Current { get; set; } = Mode.Normal;

        public static float EnemyHealth => EnemyHealths[(int)Current];
        public static float DamageTaken => DamagesTaken[(int)Current];
        public static float BossPace => BossPaces[(int)Current];
        public static bool OneHit => Current == Mode.Impossible;
        public static bool NoHealing => Current == Mode.Impossible;
        public static string Name => All[(int)Current].Name;

        public static void Save(string prefix) => PlayerPrefs.SetInt(prefix + "difficulty", (int)Current);

        // Saves from before there were modes are Normal.
        public static void Load(string prefix) =>
            Current = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(prefix + "difficulty", (int)Mode.Normal), 0, All.Length - 1);
    }
}
