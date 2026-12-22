using Script.Player;
using UnityEngine;

namespace Script.World
{
    // `target` is here only while a quest flag is set (or not yet set): the lost pup waits in the dungeon until he is
    // found, then he is at home. Changes while the player is away, never under their eyes.
    public class QuestShown : MonoBehaviour
    {
        [SerializeField] private GameObject target;
        [SerializeField] private string flag;
        [SerializeField] private bool whenSet;

        private void Start() => target.SetActive(Quests.Flagged(flag) == whenSet);

        private void Update()
        {
            bool show = Quests.Flagged(flag) == whenSet;
            if (target.activeSelf == show) return;
            PlayerHealth player = PlayerHealth.instance;
            if (player == null || Vector2.Distance(player.transform.position, transform.position) > 30f) target.SetActive(show);
        }
    }
}
