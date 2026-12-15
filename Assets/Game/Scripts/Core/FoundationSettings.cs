using UnityEngine;

namespace SheruBhai.Core
{
    // Centralized project configuration asset (Resources/FoundationSettings).
    [CreateAssetMenu(menuName = "Sheru Bhai/Foundation Settings")]
    public sealed class FoundationSettings : ScriptableObject
    {
        [Min(1)] public int targetFrameRate = 30;
        [Min(0)] public int startingMoney = 500;
        [Range(0f, 24f)] public float startingHour = 8f;
        [Min(1f)] public float dayLengthMinutes = 24f;
        [Range(0f, 1f)] public float masterVolume = 0.8f;
        public string mainMenuScene = "MainMenu";
        public string loadingScene = "Loading";
        public string worldScene = "SaanjhValley";
        [Min(0f)] public float loadingScreenMinSeconds = 0.6f;
    }
}
