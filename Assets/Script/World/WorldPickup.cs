using Script.ManagerGame;
using Script.player;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A reward to find in a connected map: an ability, coins, a charm or more max HP. The player has no double jump / dash in a scene
    // that contains its pickup until it is taken; scenes without one (Level_1-5) are not affected.
    // Kept after a checkpoint respawn like dead enemies, lost on Restart.
    public class WorldPickup : MonoBehaviour
    {
        private enum Reward { DoubleJump, Dash, Coins, Charm, Heart, WallJump, Relic, Seal, Move }

        [SerializeField] private Reward reward;
        [Tooltip("Only for the Coins reward")]
        [SerializeField] private int coins = 200;
        [Tooltip("Only for the Charm reward")]
        [SerializeField] private CharmType charm;
        [Tooltip("Only for the Move reward")]
        [SerializeField] private MoveType move;
        [SerializeField] private float bobHeight = 0.25f;

        private string id;
        private bool taken;
        private Vector3 restPosition;

        private void Awake()
        {
            id = Checkpoint.SceneObjectId(gameObject);
            taken = Checkpoint.WasKilled(id);

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) SetAbility(player, taken);
            if (taken) gameObject.SetActive(false);
            if (reward == Reward.Charm) GetComponentInChildren<SpriteRenderer>(true).sprite = RuntimeUI.CharmIcon(charm); // drawn by code, no file
            if (reward == Reward.Move) GetComponentInChildren<SpriteRenderer>(true).sprite = RuntimeUI.ScrollIcon;
            string gem = reward == Reward.Coins ? "Gold" : reward == Reward.Heart ? "Red" : reward == Reward.Move ? "Blue" : null;
            if (gem != null && !taken) // a turning gem in place of the still picture
            {
                SpriteRenderer look = GetComponentInChildren<SpriteRenderer>(true);
                look.color = Color.white; // the gem brings its own colour
                SpriteFx.Loop(look, gem, 1.8f);
            }
            restPosition = transform.position;
        }

        // A charm that was not placed in the scene: a boss leaves it where it fell (BossArena).
        public static void SpawnCharm(CharmType charm, Vector2 at)
        {
            GameObject pickup = new GameObject("Pickup - " + Charms.All[(int)charm].Name);
            pickup.SetActive(false); // Awake must see the reward, or it would take the double jump away
            pickup.transform.position = at;
            GameObject icon = new GameObject("Icon");
            icon.transform.SetParent(pickup.transform, false);
            icon.transform.localScale = Vector3.one * 1.85f;
            SpriteRenderer look = icon.AddComponent<SpriteRenderer>();
            look.sortingLayerName = "Item";
            BoxCollider2D zone = pickup.AddComponent<BoxCollider2D>(); // tall like the placed ones: easy to reach from a jump
            zone.isTrigger = true;
            zone.size = new Vector2(1.5f, 7f);
            zone.offset = new Vector2(0f, 1.5f);
            WorldPickup reward = pickup.AddComponent<WorldPickup>();
            reward.reward = Reward.Charm;
            reward.charm = charm;
            pickup.SetActive(true);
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
            bool had = reward == Reward.Charm && Charms.IsFound(charm); // collected in an earlier game
            Checkpoint.RecordKill(id);
            SetAbility(other.gameObject, true);
            if (reward == Reward.Coins) Inventory.AddCoins(coins);
            if (reward == Reward.Charm) Charms.Find(charm);
            if (reward == Reward.Move) Moves.Learn(move);
            if (reward == Reward.Heart)
            {
                Inventory.AddHeart();
                PlayerHealth.instance.AddMaxHealth(Inventory.HealthPerHeart);
            }
            WorldSave.Save();
            SpriteFx.Play(SpriteFx.Kind.Spark, transform.position, 4f, GetComponentInChildren<SpriteRenderer>());

            PlayerHUD hud = other.GetComponent<PlayerHUD>();
            if (hud != null) hud.ShowMessage(had ? Charms.All[(int)charm].Name + "\n<size=60%>Already in your collection</size>" : Message());
            gameObject.SetActive(false);
        }

        private void SetAbility(GameObject player, bool unlocked)
        {
            if (reward == Reward.DoubleJump) player.GetComponent<CharacterController2D>().DoubleJumpUnlocked = unlocked;
            if (reward == Reward.WallJump) player.GetComponent<CharacterController2D>().WallJumpUnlocked = unlocked;
            if (reward == Reward.Dash) player.GetComponent<PlayerMovement>().DashUnlocked = unlocked;
        }

        private string Message() => reward switch
        {
            Reward.DoubleJump => "Double Jump\n<size=60%>Press jump again in the air</size>",
            Reward.Dash => "Dash\n<size=60%>Press " + Keys.Name(Keys.Act.Dash) + ". It breaks walls with red crystals</size>",
            Reward.WallJump => "Climbing Claws\n<size=60%>Push against a wall to cling to it, then jump</size>",
            Reward.Charm => Charms.All[(int)charm].Name + "\n<size=60%>" + Charms.All[(int)charm].Description + ". " + Keys.Name(Keys.Act.Charms) + ": choose charms</size>",
            Reward.Heart => "Heart\n<size=60%>+" + Inventory.HealthPerHeart + " max HP</size>",
            Reward.Move => Moves.Names[(int)move] + "\n<size=60%>" + Moves.How(move) + "</size>",
            Reward.Relic => "Old Relic\n<size=60%>The Brown Rat in the village pays for these</size>",
            Reward.Seal => gameObject.name.Replace("Seal - ", "Seal of ") + "\n<size=60%>" + Quests.SealsFound + " / " + Quests.SealCount + " seals. The Sealed Gate waits in the first cave</size>",
            _ => "+" + coins * Pacts.CoinScale + " coins"
        };
    }
}
