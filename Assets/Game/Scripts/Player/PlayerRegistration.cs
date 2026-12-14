using SheruBhai.Core;
using UnityEngine;

namespace SheruBhai.Player
{
    public sealed class PlayerRegistration : MonoBehaviour
    {
        private GameManager owner;
        private void Start()
        {
            owner = GameManager.Instance;
            if (owner == null || !owner.Players.Register(transform))
                Debug.LogError("Player registration failed; check bootstrap or duplicate actors.", this);
        }
        private void OnDestroy()
        {
            if (owner != null && owner.IsInitialized) owner.Players.Unregister(transform);
        }
    }
}
