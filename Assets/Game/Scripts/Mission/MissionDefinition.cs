using UnityEngine;

namespace SheruBhai.Mission
{
    [CreateAssetMenu(menuName = "Sheru Bhai/Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string description;
        [Min(1)] public int requiredProgress = 1;
        [Min(0)] public int reward;
    }
}
