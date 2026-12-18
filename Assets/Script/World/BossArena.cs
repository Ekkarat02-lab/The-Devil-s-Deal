using System.Collections;
using Script.Enemy;
using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // Trigger zone of a boss room: the first step inside shuts the door and starts the fight; the boss's death opens it.
    // Dying reloads the scene, so the door is open and the boss at full health again.
    public class BossArena : MonoBehaviour
    {
        [SerializeField] private Boss boss;
        [Tooltip("Open until the fight starts")]
        [SerializeField] private GameObject door;
        [Tooltip("Optional: the way on, shut until the boss is dead")]
        [SerializeField] private GameObject exit;
        [SerializeField] private string winMessage = "Boss defeated";
        [Tooltip("The last boss: the end screen follows the message")]
        [SerializeField] private bool endsGame;
        [Tooltip("Optional: a charm left where the boss fell")]
        [SerializeField] private bool givesCharm;
        [SerializeField] private CharmType charm;

        public Boss Boss => boss; // BossFightMode: which arena holds the chosen boss

        private PlayerHUD hud;
        private bool started;
        private Vector2 bossSpot;

        private void Awake()
        {
            bossSpot = GetComponent<Collider2D>().bounds.center;
            door.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // boss is null when it was beaten before.
            if (started || boss == null || !other.CompareTag("Player"))
            {
                return;
            }

            started = true;
            hud = other.GetComponent<PlayerHUD>();
            door.SetActive(true);
            StartCoroutine(Begin(other.transform));
        }

        // The boss speaks the first time only (not in the Boss Fight mode), then the fight starts.
        private IEnumerator Begin(Transform player)
        {
            string seen = $"{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}/cutscene/{boss.Title}";
            if (!BossFight.Active && !Checkpoint.WasKilled(seen))
            {
                Checkpoint.RecordKill(seen); // saved with the world: dying to the boss does not show it again
                yield return Cutscene.BossIntro(boss);
            }
            if (boss == null) yield break;
            boss.BeginFight(player, GetComponent<Collider2D>().bounds);
            if (hud != null) hud.ShowBoss(boss.Title, boss.GetComponent<EnemyRecieveDamage>());
        }

        private void Update()
        {
            if (boss != null)
            {
                bossSpot = boss.GetComponent<Collider2D>().bounds.center;
                return;
            }

            enabled = false;
            door.SetActive(false);
            if (exit != null) exit.SetActive(false);
            if (started)
            {
                WorldSave.Save();
                if (hud != null) hud.ShowMessage(winMessage);
            }
            if (endsGame && !WorldSave.Ended) StartCoroutine(End());
            if (givesCharm && !Charms.IsFound(charm)) WorldPickup.SpawnCharm(charm, OnFloor(bossSpot)); // also when it was left behind
        }

        private static Vector2 OnFloor(Vector2 at)
        {
            var solid = new ContactFilter2D { useTriggers = false };
            solid.SetLayerMask(LedgeCheck.DefaultGround);
            RaycastHit2D[] floor = new RaycastHit2D[1];
            return Physics2D.Raycast(at, Vector2.down, solid, floor, 30f) > 0 ? floor[0].point + Vector2.up * 1.2f : at;
        }

        private static IEnumerator End()
        {
            yield return new WaitForSeconds(4f); // the win message and the boss's explosion first
            // Dead at the same moment: the Game Over screen comes first, and the respawn shows this again.
            if (PlayerHealth.instance == null || PlayerHealth.instance.IsDead) yield break;
            yield return Cutscene.Ending();
            WorldSave.Save(); // the kill too, when the player respawned before the boss had fallen
            WorldSave.MarkEnded();
            PauseMenu.ShowEnd();
        }
    }
}
