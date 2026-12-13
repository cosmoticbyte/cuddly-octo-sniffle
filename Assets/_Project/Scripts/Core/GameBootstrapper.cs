using ApnaShehar.UI;
using UnityEngine;

namespace ApnaShehar.Core
{
    /// <summary>
    /// Ensures core systems exist and applies mobile-friendly runtime defaults.
    /// Add one instance to the first loaded scene
    /// (TestSceneBuilder does this automatically).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrapper : MonoBehaviour
    {
        [Header("Auto-create missing systems")]
        [SerializeField] private bool _createGameManagerIfMissing = true;
        [SerializeField] private bool _createMobileControlsIfMissing = true;

        [Header("Performance")]
        [SerializeField] private int _androidTargetFrameRate = 30;

        private void Awake()
        {
            if (_createGameManagerIfMissing && GameManager.Instance == null)
                new GameObject("GameManager").AddComponent<GameManager>();

            if (_createMobileControlsIfMissing && MobileControls.Instance == null)
                new GameObject("MobileControls").AddComponent<MobileControls>();

            // Mobile-first defaults: stable frame rate over uncapped tearing.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate =
                Application.platform == RuntimePlatform.Android ? _androidTargetFrameRate : -1;

            // The game is an offline single-player experience; keep the screen awake.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
