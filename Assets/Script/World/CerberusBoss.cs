using System;
using System.Collections;
using UnityEngine;

namespace Script.World
{
    // The three-headed hound at the bottom of World_2 (Prefab/Enemy/CerberusBoss). The Broodmother's moves with the same
    // warning colours, so a colour always asks for the same dodge: red = leaps onto the player, yellow = charges wall to wall
    // (jump over it), green = howls up hellhound pups that run along the floor, orange = spits fire into the air that rains
    // down where the sparks were. Its own: blue-white = the three heads breathe a fan of fire at the player (move out of the line).
    public class CerberusBoss : BroodBoss
    {
        [SerializeField] private float breathSpeed = 15f;

        private static readonly Color BreathColor = new Color(0.55f, 0.8f, 1f);

        protected override string DefaultTitle => "Cerberus";
        protected override Func<IEnumerator>[] Moves => new Func<IEnumerator>[] { Pounce, Skitter, Breath, Brood, Venom };
        protected override bool IsRanged(int move) => move >= 2; // Breath, pups, fire rain

        private IEnumerator Breath()
        {
            for (int volley = 0; volley < (phaseTwo ? 3 : 2) && PlayerAlive; volley++)
            {
                float facing = FacePlayer();
                yield return Warn(BreathColor, (volley == 0 ? windup : windup * 0.6f) * Pace, new Vector3(1.1f, 0.95f, 1f));
                Vector2 mouth = new Vector2(BodyX + facing * body.size.x * Mathf.Abs(transform.localScale.x) * 0.55f, body.bounds.center.y + body.bounds.extents.y * 0.4f);
                Vector2 aim = ((Vector2)player.position - mouth).normalized;
                // One per head; from half health two more, wider.
                float[] angles = phaseTwo ? new[] { -26f, -13f, 0f, 13f, 26f } : new[] { -16f, 0f, 16f };
                foreach (float angle in angles) Shoot(mouth, Quaternion.Euler(0f, 0f, angle) * aim, breathSpeed, BreathColor);
                yield return new WaitForSeconds(0.45f);
            }
        }
    }
}
