using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // A wall that breaks when the player dashes into it. Stays broken after a checkpoint respawn.
    public class DashWall : MonoBehaviour
    {
        private string id;

        private void Awake()
        {
            id = Checkpoint.SceneObjectId(gameObject);
            if (Checkpoint.WasKilled(id)) gameObject.SetActive(false);
        }

        // Stay, not Enter: the dash often starts with the player already pressed against the wall.
        private void OnCollisionStay2D(Collision2D collision)
        {
            PlayerMovement player = collision.collider.GetComponent<PlayerMovement>();
            if (player == null || !player.IsDashing)
            {
                return;
            }

            Checkpoint.RecordKill(id);
            WorldSave.Save();
            Script.player.CameraFollow.Shake(0.3f, 0.25f);
            gameObject.SetActive(false);
        }
    }
}
