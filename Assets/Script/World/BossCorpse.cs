using UnityEngine;

namespace Script.World
{
    // The body lands on the floor but doesn't stand in the player's way. (The floor and the player share a layer,
    // so the collider's own layer settings can't tell them apart.)
    [RequireComponent(typeof(Collider2D))]
    public class BossCorpse : MonoBehaviour
    {
        private void Awake()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) Physics2D.IgnoreCollision(GetComponent<Collider2D>(), player.GetComponent<Collider2D>());
        }
    }
}
