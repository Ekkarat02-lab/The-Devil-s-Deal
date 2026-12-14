using UnityEngine;

namespace Script.ManagerGame
{
    // Master volume, saved between game sessions. Applied before the first scene loads, so it also
    // holds when a level is started straight from the editor without going through the Main Menu.
    public static class GameSettings
    {
        private const string VolumeKey = "volume";

        public static float Volume => AudioListener.volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        }

        public static void SetVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        }
    }
}
