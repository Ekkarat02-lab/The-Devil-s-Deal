using UnityEngine;

namespace Script.Enemy
{
    public class CheckDevil : MonoBehaviour
    {
        public EmeyWinner displayWinner;

        // Stay, not Enter: a player already standing in the zone when the last enemy dies still wins.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            // Bullets are tagged "Enemy" too, so a tag check never passed while one was in flight.
            if (FindAnyObjectByType<EnemyRecieveDamage>() == null && displayWinner != null)
            {
                displayWinner.DisplayWinner("Winner");
            }
        }
    }
}
