using UnityEngine;

namespace SheruBhai.Core
{
    // LateUpdate on GameManager (-1000) ran before orbit cameras. Clear only after ALL consumers.
    [DefaultExecutionOrder(1000)]
    public sealed class InputFrameEnd : MonoBehaviour
    {
        private InputManager input;
        public void Bind(InputManager source) => input = source;
        private void LateUpdate() => input?.EndFrame();
    }
}
