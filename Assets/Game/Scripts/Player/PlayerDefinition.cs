using UnityEngine;

namespace SheruBhai.Player
{
    [CreateAssetMenu(menuName = "Sheru Bhai/Player Definition")]
    public sealed class PlayerDefinition : ScriptableObject
    {
        public GameObject prefab;
        [TextArea] public string assetDescription = "Original articulated Indian male placeholder; no external model or animation downloads.";
    }
}
