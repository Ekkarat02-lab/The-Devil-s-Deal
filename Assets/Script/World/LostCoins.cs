using Script.Enemy;
using Script.ManagerGame;
using Script.player;
using Script.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.World
{
    // Dying in World_1 drops every coin where the player last stood; touching the pile (CoinPile) gives them back.
    // Dying again first loses that pile for good, like Hollow Knight's shade. Kept in World_1's save.
    // On the player as a component: remembers the last floor it stood on, for deaths in a pit.
    public class LostCoins : MonoBehaviour
    {
        private const string AmountKey = "world.lost.coins";
        private const string XKey = "world.lost.x";
        private const string YKey = "world.lost.y";

        public static int Amount { get; private set; }
        public static Vector2 Spot { get; private set; }

        private CharacterController2D controller;
        private Vector2 lastFloor;

        // Also where Spikes send the player back to.
        public Vector2 LastFloor => lastFloor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Amount = 0;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != WorldSave.SceneName) return;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) player.AddComponent<LostCoins>();
            if (Amount > 0) CoinPile.Place(Spot, Amount);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController2D>();
            lastFloor = transform.position;
        }

        private void FixedUpdate()
        {
            if (controller != null && controller.IsGrounded() && !Hazards.IsUnsafe(transform.position)) lastFloor = transform.position;
        }

        // PlayerHealth, on death.
        public static void Drop(GameObject player)
        {
            if (SceneManager.GetActiveScene().name != WorldSave.SceneName) return;
            Vector2 at = player.transform.position;
            // Fell into a pit: the pile waits on the last floor instead, where it can be reached.
            var solid = new ContactFilter2D { useTriggers = false };
            solid.SetLayerMask(LedgeCheck.DefaultGround);
            RaycastHit2D[] hits = new RaycastHit2D[4];
            int count = Physics2D.Raycast(at, Vector2.down, solid, hits, 4f);
            Rigidbody2D own = player.GetComponent<Rigidbody2D>();
            bool onFloor = false;
            for (int i = 0; i < count; i++)
            {
                if (own != null && hits[i].collider.attachedRigidbody == own) continue; // the player is on the floor's layer
                onFloor = !hits[i].collider.CompareTag("DeathZone");
                break;
            }
            if ((!onFloor || Hazards.IsUnsafe(at)) && player.TryGetComponent(out LostCoins tracker)) at = tracker.lastFloor; // not on spikes either

            // The old pile is lost; gone now, so the falling body can't pick it up.
            foreach (CoinPile old in FindObjectsByType<CoinPile>()) Destroy(old.gameObject);

            int coins = Inventory.Coins;
            Inventory.Spend(coins);
            Amount = coins; // the old pile, if any, is gone
            Spot = at;
            if (!WorldSave.Active) return; // a test run from the Editor leaves the real save alone
            if (coins > 0)
            {
                PlayerPrefs.SetInt(AmountKey, coins);
                PlayerPrefs.SetFloat(XKey, at.x);
                PlayerPrefs.SetFloat(YKey, at.y);
            }
            else PlayerPrefs.DeleteKey(AmountKey);
            // Everything as it is now, coins 0: enemies killed stay dead (no farming the coins again) and
            // whatever was bought, found or learned since the last save is kept.
            WorldSave.Save();
            PlayerPrefs.Save();
        }

        // CoinPile, when touched.
        public static void Recover()
        {
            int coins = Amount;
            Amount = 0;
            Inventory.AddCoins(coins, false);
            if (!WorldSave.Active) return;
            PlayerPrefs.DeleteKey(AmountKey);
            WorldSave.SetSavedCoins(WorldSave.SavedCoins + coins); // safe now, even if the game is quit before the next save
            PlayerPrefs.Save();
        }

        // WorldSave: Continue reads the pile, a new world has none.
        public static void Load()
        {
            Amount = PlayerPrefs.GetInt(AmountKey, 0);
            Spot = new Vector2(PlayerPrefs.GetFloat(XKey), PlayerPrefs.GetFloat(YKey));
        }

        public static void Forget()
        {
            Amount = 0;
            PlayerPrefs.DeleteKey(AmountKey);
        }
    }
}
