using Script.ManagerGame;
using Script.player;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A reward to find in a connected map: an ability or coins. The player has no double jump / dash in a scene
    // that contains its pickup until it is taken; scenes without one (Level_1-5) are not affected.
    // Kept after a checkpoint respawn like dead enemies, lost on Restart.
    public class WorldPickup : MonoBehaviour
    {
        private enum Reward { DoubleJump, Dash, Coins }

        [SerializeField] private Reward reward;
        [Tooltip("Only for the Coins reward")]
        [SerializeField] private int coins = 200;
        [SerializeField] private float bobHeight = 0.25f;

        private string id;
        private bool taken;
        private Vector3 restPosition;

        private void Awake()
        {
            id = Checkpoint.SceneObjectId(gameObject);
            taken = Checkpoint.WasKilled(id);
            restPosition = transform.position;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) SetAbility(player, taken);
            if (taken) gameObject.SetActive(false);
        }

        private void Update()
        {
            transform.position = restPosition + Vector3.up * (Mathf.Sin(Time.time * 3f) * bobHeight);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.CompareTag("Player"))
            {
                return;
            }

            taken = true;
            Checkpoint.RecordKill(id);
            SetAbility(other.gameObject, true);
            if (reward == Reward.Coins) Inventory.AddCoins(coins);

            PlayerHUD hud = other.GetComponent<PlayerHUD>();
            if (hud != null) hud.ShowMessage(Message());
            gameObject.SetActive(false);
        }

        private void SetAbility(GameObject player, bool unlocked)
        {
            if (reward == Reward.DoubleJump) player.GetComponent<CharacterController2D>().DoubleJumpUnlocked = unlocked;
            if (reward == Reward.Dash) player.GetComponent<PlayerMovement>().DashUnlocked = unlocked;
        }

        private string Message() => reward switch
        {
            Reward.DoubleJump => "Double Jump\n<size=60%>Press jump again in the air</size>",
            Reward.Dash => "Dash\n<size=60%>Press 1. It breaks walls with red crystals</size>",
            _ => "+" + coins + " coins"
        };
    }
}
