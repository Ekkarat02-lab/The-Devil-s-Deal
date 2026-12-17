using Script.ManagerGame;
using Script.PlayerAttack;
using UnityEngine;

namespace Script.Player
{
    // Slashes that hit fill the focus bar; holding F on the ground turns a third of it into health. The player stands
    // still meanwhile, and being hit breaks it off. Added to the player by PlayerHealth at runtime, empty in every scene.
    public class PlayerFocus : MonoBehaviour
    {
        public const KeyCode Key = KeyCode.F;
        public const int Heals = 3; // in a full bar
        private const float HitGain = 1f / 9f;
        private const float HoldTime = 1f;
        private const float HealFraction = 0.25f;
        private static readonly Color Glow = new Color(0.45f, 1f, 0.9f);

        public static PlayerFocus Instance { get; private set; }
        public float Energy { get; private set; }
        public bool Focusing => movement.Rooted;
        public bool Ready => Energy > 1f / Heals - 0.001f && health.CurrentHealth < health.MaxHealth && !Difficulty.NoHealing;

        private PlayerHealth health;
        private PlayerMovement movement;
        private Attack attack;
        private SpriteRenderer look;
        private float held;

        private void Awake()
        {
            Instance = this;
            health = GetComponent<PlayerHealth>();
            movement = GetComponent<PlayerMovement>();
            attack = GetComponent<Attack>();
            look = GetComponent<SpriteRenderer>();
        }

        private void Update() => Focus(Input.GetKey(Key));

        private void OnDisable() => Focus(false);

        public void GainFromHit() => Energy = Mathf.Min(1f, Energy + HitGain);

        private void Focus(bool holding)
        {
            if (PauseMenu.IsPaused) return;

            bool focusing = holding && Ready && !health.IsDead && movement.CanFocus && !attack.IsBusy;
            if (movement.Rooted && !focusing) look.color = Color.white;
            movement.Rooted = focusing;
            if (!focusing)
            {
                held = 0f;
                return;
            }

            held += Time.deltaTime;
            float holdTime = HoldTime * Charms.FocusTimeScale;
            look.color = Color.Lerp(Color.white, Glow, held / holdTime);
            if (held < holdTime) return;

            held = 0f;
            Energy = Mathf.Max(0f, Energy - 1f / Heals);
            health.HealFromPotion(Mathf.RoundToInt(health.MaxHealth * HealFraction));
        }
    }
}
