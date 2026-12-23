using System.Collections.Generic;
using UnityEngine;

namespace Script.Enemy
{
    // Implemented by enemy movement scripts that can step out of the way of a slash.
    public interface IDodger
    {
        // away: -1 or 1. False when there is no room to dodge.
        bool Dodge(float away);
    }

    // What enemies know beyond their own eyes: the player's sword swings, fights nearby, and how well the player is doing.
    public static class EnemyBrain
    {
        // ---- Difficulty that follows the player: dying lowers it, killing at good health raises it. Kept between games.
        private const string SkillKey = "ai.skill";
        private const float MinSkill = 0.7f, MaxSkill = 1.3f;
        private const float DeathStep = 0.1f, KillStep = 0.005f; // even when one death comes every 20 clean kills
        private const float HealthyFraction = 0.6f;

        // Times the enemies' damage and (bosses aside) health, and how often they dodge.
        public static float Skill => PlayerPrefs.GetFloat(SkillKey, 1f);

        private static void SetSkill(float value)
        {
            PlayerPrefs.SetFloat(SkillKey, Mathf.Clamp(value, MinSkill, MaxSkill));
            PlayerPrefs.Save();
        }

        public static void PlayerDied() => SetSkill(Skill - DeathStep);

        public static void EnemyKilled()
        {
            Script.Player.PlayerHealth player = Script.Player.PlayerHealth.instance;
            if (player != null && !player.IsDead && player.CurrentHealth >= player.MaxHealth * HealthyFraction) SetSkill(Skill + KillStep);
        }

        // ---- Calls for help: an enemy that is hit makes the others close by come for the player.
        private const float AlertRadius = 9f, AlertTime = 3f;
        private static Vector2 alertAt;
        private static float alertUntil = float.NegativeInfinity;

        public static void Alert(Vector2 position)
        {
            alertAt = position;
            alertUntil = Time.time + AlertTime;
        }

        public static bool Alerted(Vector2 position) =>
            Time.time < alertUntil && !Script.World.SafeZone.PlayerInside && (position - alertAt).sqrMagnitude <= AlertRadius * AlertRadius;

        // ---- Seeing a slash coming: enemies right in front of the player may jump back, now and then.
        private const float DodgeChance = 0.3f, DodgeCooldown = 1.5f;
        private const float SwingReach = 3.5f;
        private static readonly Collider2D[] near = new Collider2D[32];
        private static readonly HashSet<EnemyRecieveDamage> asked = new HashSet<EnemyRecieveDamage>();
        private static readonly Dictionary<EnemyRecieveDamage, float> nextDodge = new Dictionary<EnemyRecieveDamage, float>();

        // facing: the way the player faces, -1 or 1.
        public static void Swing(Vector2 player, float facing)
        {
            ContactFilter2D enemies = new ContactFilter2D { useTriggers = true };
            enemies.SetLayerMask(1 << 7);
            int count = Physics2D.OverlapCircle(player + Vector2.right * (facing * SwingReach * 0.8f), SwingReach, enemies, near);
            asked.Clear();
            for (int i = 0; i < count; i++)
            {
                EnemyRecieveDamage enemy = near[i].GetComponentInParent<EnemyRecieveDamage>();
                if (enemy == null || !asked.Add(enemy) || enemy.GetComponent<Script.World.Boss>() != null) continue;
                if ((enemy.transform.position.x - player.x) * facing < 0f) continue; // behind the player
                if (nextDodge.TryGetValue(enemy, out float next) && Time.time < next) continue;
                nextDodge[enemy] = Time.time + DodgeCooldown;
                if (Random.value >= DodgeChance * Skill) continue;

                foreach (IDodger dodger in enemy.GetComponents<IDodger>())
                {
                    if (((Behaviour)dodger).enabled && dodger.Dodge(facing)) break;
                }
            }
        }

        // ---- Coming from both sides: every enemy that is after the player says from which side (-1 left of them, 1 right).
        // A flyer with another enemy already on its side, and nobody on the other, goes round to the player's back.
        private const float EngagedTime = 1.5f; // slimes only say so once a hop
        private static readonly Dictionary<Object, (float side, float until, int order)> engaged = new Dictionary<Object, (float, float, int)>();
        private static int engagedCount;

        public static void Engage(Object who, float side)
        {
            int order = engaged.TryGetValue(who, out (float side, float until, int order) old) ? old.order : engagedCount++;
            engaged[who] = (Mathf.Sign(side), Time.time + EngagedTime, order);
        }

        // Of several on one side only the one that came first stays: otherwise they would all swap sides together.
        public static bool ShouldFlank(Object me, float side)
        {
            int mine = engaged.TryGetValue(me, out (float side, float until, int order) own) ? own.order : int.MaxValue;
            bool ahead = false;
            foreach (KeyValuePair<Object, (float side, float until, int order)> other in engaged)
            {
                if (other.Key == me || other.Key == null || Time.time >= other.Value.until) continue; // null: it died
                if (other.Value.side != Mathf.Sign(side)) return false; // the other side is taken
                if (other.Value.order < mine) ahead = true;
            }
            return ahead;
        }

        // ---- Walkers that lose the player go to where they last saw them and wait there, before they patrol again.
        public const float SearchTime = 3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            engaged.Clear();
            nextDodge.Clear();
            alertUntil = float.NegativeInfinity;
        }

        // ---- Healing in sight: enemies that see the player hold F come at once, faster, to break it off. Find a safe spot first.
        public const float HealSight = 14f, HealRush = 1.6f;

        public static bool PlayerHealing => Script.Player.PlayerFocus.Instance != null && Script.Player.PlayerFocus.Instance.Focusing;

        public static bool SeesHealing(Vector2 eyes, Collider2D player) => PlayerHealing && EnemySight.Sees(eyes, player, HealSight);

        // ---- Walkers: drop off a ledge after a player below, when there is floor to land on at about the player's height.
        private const float MaxDrop = 12f;
        private static readonly RaycastHit2D[] floor = new RaycastHit2D[1];

        public static bool CanDropTo(Collider2D body, float directionX, Transform player)
        {
            if (player == null || body == null) return false;
            Bounds bounds = body.bounds;
            if (player.position.y > bounds.min.y - 1f) return false;

            ContactFilter2D ground = new ContactFilter2D { useTriggers = false };
            ground.SetLayerMask(LedgeCheck.DefaultGround);
            Vector2 ahead = new Vector2(bounds.center.x + Mathf.Sign(directionX) * (bounds.extents.x + 0.6f), bounds.min.y);
            if (Physics2D.Raycast(ahead, Vector2.down, ground, floor, MaxDrop) == 0) return false; // a pit
            Collider2D landing = floor[0].collider;
            return !landing.CompareTag("DeathZone") && !landing.CompareTag("Player") && floor[0].point.y > player.position.y - 4f;
        }

        // ---- Walkers back off for a moment when badly hurt, once.
        public const float RetreatHealth = 0.3f, RetreatTime = 1.5f;
        public const float ComeBackTime = 3f; // after backing off it still knows where the player is, though out of sight

        public static bool StartsRetreat(EnemyRecieveDamage damage, ref bool retreated)
        {
            if (retreated || damage == null || damage.health > damage.maxhealth * RetreatHealth) return false;
            retreated = true;
            return true;
        }
    }
}
