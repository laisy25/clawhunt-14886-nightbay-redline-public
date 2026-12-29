using UnityEngine;

namespace NightbayRedline.Game
{
    /// <summary>
    /// Creates the whole game at runtime. No prefab or serialized scene object is required:
    /// the minimal Main scene can stay empty, and pressing Play in any scene boots the game.
    /// </summary>
    public static class ApexDriftBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Init()
        {
            if (Object.FindObjectOfType<ApexDriftApp>() != null) return;
            GameObject go = new GameObject("NightbayRedline");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ApexDriftApp>();
        }
    }
}
