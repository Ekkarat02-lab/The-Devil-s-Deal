using Script.Player;
using UnityEngine;

namespace Script.World
{
    // Shows its text while the player stands at the sign. (Level_1's Sign_NPC needs a key press and its own window.)
    [RequireComponent(typeof(Collider2D))]
    public class SignPost : MonoBehaviour
    {
        [TextArea] [SerializeField] private string text;

        private void OnTriggerEnter2D(Collider2D other) => Show(other, float.PositiveInfinity);

        private void OnTriggerExit2D(Collider2D other) => Show(other, 0f);

        private void Show(Collider2D other, float seconds)
        {
            if (other.CompareTag("Player") && other.TryGetComponent(out PlayerHUD hud)) hud.ShowMessage(text, seconds);
        }
    }
}
