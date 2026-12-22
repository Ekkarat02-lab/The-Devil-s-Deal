using UnityEngine;
using UnityEngine.UI;

namespace Script.Level_System
{
    // On the player: makes sure the ExperienceManager (saves, Continue, level select) exists. Characters no longer
    // level up; the old levels' LEVEL/EXP texts are hidden.
    public class Character : MonoBehaviour
    {
        public Text experienceText;
        public Text levelText;

        private void Awake()
        {
            if (ExperienceManager.Instance == null) new GameObject("ExperienceManager").AddComponent<ExperienceManager>();
            if (experienceText != null) experienceText.gameObject.SetActive(false);
            if (levelText != null) levelText.gameObject.SetActive(false);
        }
    }
}
