using System.Collections;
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

        private PlayerHUD hud;
        private bool started;

        private void Awake()
        {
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
            boss.BeginFight(other.transform, GetComponent<Collider2D>().bounds);
        }

        private void Update()
        {
            if (boss != null)
            {
                return;
            }

            enabled = false;
            door.SetActive(false);
            if (exit != null) exit.SetActive(false);
            if (!started)
            {
                return;
            }

            WorldSave.Save();
            if (hud != null) hud.ShowMessage(winMessage);
            if (endsGame) StartCoroutine(End());
        }

        private static IEnumerator End()
        {
            yield return new WaitForSeconds(4f); // the win message and the boss's explosion first
            PauseMenu.ShowEnd();
        }
    }
}
