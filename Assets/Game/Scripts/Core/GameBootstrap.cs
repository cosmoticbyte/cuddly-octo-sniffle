using UnityEngine;

namespace SheruBhai.Core
{
    // Scene entry point for Bootstrap.unity. It guarantees the persistent
    // composition root exists, then hands over to the loading flow.
    [DefaultExecutionOrder(-1100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            EnsureRoot();
        }

        private void Start()
        {
            var game = EnsureRoot();
            if (game != null) game.BootInitial();
        }

        public static GameManager EnsureRoot()
        {
            if (GameManager.Instance != null) return GameManager.Instance;
            var root = new GameObject("Sheru Bhai Systems");
            return root.AddComponent<GameManager>();
        }
    }
}
