using Script.Player;
using UnityEngine;

namespace Script.World
{
    // Trigger zone of a boss room: the first step inside shuts the door and starts the fight; the boss's death opens it.
    // Dying reloads the scene, so the door is open and the boss at full health again.
    public class BossArena : MonoBehaviour
    {
        [SerializeField] private DevilBoss boss;
        [SerializeField] private GameObject door;

        private PlayerHUD hud;
        private bool started;

        private void Awake()
        {
            door.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // boss is null when it was beaten before a checkpoint respawn.
            if (started || boss == null || !other.CompareTag("Player"))
            {
                return;
            }

            started = true;
            hud = other.GetComponent<PlayerHUD>();
            door.SetActive(true);
            boss.BeginFight(other.transform);
        }

        private void Update()
        {
            if (!started || boss != null)
            {
                return;
            }

            started = false;
            door.SetActive(false);
            if (hud != null) hud.ShowMessage("Boss defeated");
        }
    }
}
