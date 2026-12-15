using System.Collections;
using Script.ManagerGame;
using UnityEngine;

namespace Script.World
{
    // A door that opens only from one side: put the trigger collider on that side, the solid one in the doorway.
    // Once open it stays open after dying and respawning at a checkpoint (Restart closes it again).
    public class ShortcutGate : MonoBehaviour
    {
        [SerializeField] private Transform door;
        [Tooltip("How far the door slides up")]
        [SerializeField] private float openHeight = 7f;
        [SerializeField] private float openTime = 0.6f;

        private string id;
        private bool open;

        private void Awake()
        {
            id = Checkpoint.SceneObjectId(gameObject);
            if (Checkpoint.WasKilled(id))
            {
                open = true;
                door.gameObject.SetActive(false);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (open || !other.CompareTag("Player"))
            {
                return;
            }

            open = true;
            Checkpoint.RecordKill(id); // the same "gone for this run" list as dead enemies
            WorldSave.Save();
            Script.player.CameraFollow.Shake(openTime, 0.08f);
            StartCoroutine(Slide());
        }

        private IEnumerator Slide()
        {
            Vector3 closed = door.position;
            for (float t = 0f; t < openTime; t += Time.deltaTime)
            {
                door.position = closed + Vector3.up * (openHeight * t / openTime);
                yield return null;
            }
            door.gameObject.SetActive(false);
        }
    }
}
