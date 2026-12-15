using UnityEngine;

namespace Script.ManagerGame
{
    // Hits on enemies less than Window seconds apart build a combo. Each hit in it adds 5% to the coins and EXP
    // of the next kills, up to x2 at 20 hits. Counted by EnemyRecieveDamage, shown by PlayerHUD.
    public static class Combo
    {
        public const float Window = 2f;
        private const float BonusPerHit = 0.05f;
        private const int MaxBonusHits = 20;

        private static int count;
        private static float lastHitTime;

        public static float TimeLeft => count > 0 ? Mathf.Max(0f, lastHitTime + Window - Time.time) : 0f;
        public static int Count => TimeLeft > 0f ? count : 0;
        public static float RewardMultiplier => 1f + BonusPerHit * Mathf.Min(Count, MaxBonusHits);

        public static void RegisterHit()
        {
            count = Count + 1; // a combo that ran out starts again at 1
            lastHitTime = Time.time;
        }

        // Time.time starts again at 0 in every Editor Play session; an old lastHitTime would look like a live combo.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            count = 0;
        }
    }
}
