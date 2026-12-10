using UnityEngine;

namespace Script.Enemy
{
    public class CheckDevil : MonoBehaviour
    {
        public EmeyWinner displayWinner;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (GameObject.FindGameObjectWithTag("Enemy") == null && displayWinner != null)
            {
                displayWinner.DisplayWinner("Winner");
            }
        }
    }
}
