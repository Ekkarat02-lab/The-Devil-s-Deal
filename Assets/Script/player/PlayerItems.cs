using Script.ManagerGame;
using UnityEngine;

namespace Script.Player
{
    // Uses inventory items with their keys (Q: Health Potion, R: Power Potion); PlayerHUD shows them.
    // Added to the player by PlayerHealth at runtime.
    public class PlayerItems : MonoBehaviour
    {
        private const int PotionHeal = 50;
        private const float PowerMultiplier = 2f;
        private const float PowerSeconds = 10f;

        private PlayerHealth health;
        private Script.PlayerAttack.Attack attack;

        private void Awake()
        {
            health = GetComponent<PlayerHealth>();
            attack = GetComponent<Script.PlayerAttack.Attack>();
        }

        private void Update()
        {
            if (PauseMenu.IsPaused || health == null || health.IsDead)
            {
                return;
            }

            // Heal first, then take the potion: at full health nothing is used up.
            if (Script.ManagerGame.Keys.Down(Inventory.Items[(int)ItemType.HealthPotion].UseKey) &&
                Inventory.Count(ItemType.HealthPotion) > 0 && health.HealFromPotion(PotionHeal))
            {
                Inventory.TakeOne(ItemType.HealthPotion);
            }

            if (Script.ManagerGame.Keys.Down(Inventory.Items[(int)ItemType.PowerPotion].UseKey) && attack != null &&
                Inventory.TakeOne(ItemType.PowerPotion))
            {
                attack.BoostDamage(PowerMultiplier, PowerSeconds);
            }
        }
    }
}
