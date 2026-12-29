using UnityEngine;
using UnityEngine.SceneManagement;

namespace Script.ManagerGame
{
    public class Regame : MonoBehaviour
    {
        public void ResetTheGame() => SceneFade.Then(() =>
        {
            // Same as Restart in the pause menu: without this the enemies came back but their coins and EXP were kept.
            Checkpoint.Clear();
            ExperienceManager.RestoreLevelStart();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
    }
}
