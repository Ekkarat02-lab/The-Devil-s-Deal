using UnityEngine;

namespace Script.World
{
    // A plate in the floor that holds its door open while a PushBlock rests on it. The player is too light.
    [RequireComponent(typeof(Collider2D))]
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] private PuzzleDoor door;

        private int weights;
        private Transform look;
        private SpriteRenderer[] stones;
        private Vector3 up;

        private void Awake()
        {
            look = transform.GetChild(0);
            stones = look.GetComponentsInChildren<SpriteRenderer>();
            up = look.localPosition;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PushBlock>() == null) return;
            weights++;
            Press();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PushBlock>() == null) return;
            weights = Mathf.Max(0, weights - 1);
            Press();
        }

        private void Press()
        {
            bool down = weights > 0;
            look.localPosition = up + (down ? Vector3.down * 0.15f : Vector3.zero);
            foreach (SpriteRenderer stone in stones) stone.color = down ? new Color(0.6f, 1f, 0.6f) : Color.white;
            door.SetOpen(down);
        }
    }
}
