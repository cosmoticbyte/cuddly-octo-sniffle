using SheruBhai.Player;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SheruBhai.Core
{
    // Shared menu camera and Phase 2 practice-yard scene integration.
    public sealed class FoundationPreview : MonoBehaviour
    {
        [SerializeField] private bool buildTestArea;
        private Material groundMaterial, accentMaterial;
        private void Awake()
        {
            var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = new Vector3(8, 7, -10);
            cameraObject.transform.LookAt(new Vector3(0, 1, 0));
            var camera = cameraObject.GetComponent<UnityEngine.Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.2f, 0.26f);
            camera.farClipPlane = 120f;
            if (!buildTestArea) return;
            var template = Resources.Load<Material>("FoundationLit");
            if (template == null || GraphicsSettings.currentRenderPipeline == null)
            {
                Debug.LogError("Foundation requires URP. Apply Project Configuration before Play.", this);
                return;
            }
            groundMaterial = new Material(template) { color = new Color(0.43f, 0.39f, 0.28f) };
            accentMaterial = new Material(template) { color = new Color(0.18f, 0.45f, 0.34f) };
            var lightObject = new GameObject("Sun", typeof(Light));
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.rotation = Quaternion.Euler(50, -30, 0);
            var sun = lightObject.GetComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.2f; sun.shadows = LightShadows.Hard;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
            Primitive("Ground", PrimitiveType.Cube, new Vector3(0, -0.25f, 0), new Vector3(40, 0.5f, 40), groundMaterial);
            gameObject.AddComponent<PlayerTestYard>().Build(groundMaterial, accentMaterial);
            var definition = Resources.Load<PlayerDefinition>("PlayerDefinition");
            if (definition == null || definition.prefab == null)
            {
                Debug.LogError("Missing PlayerDefinition/prefab.", this);
                return;
            }
            Instantiate(definition.prefab, new Vector3(0, 0.06f, -8), Quaternion.identity, transform);
            Physics.SyncTransforms();
        }
        private GameObject Primitive(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(type); obj.name = label;
            obj.transform.SetParent(transform, false); obj.transform.position = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }
        private void OnDestroy()
        {
            if (groundMaterial != null) Destroy(groundMaterial);
            if (accentMaterial != null) Destroy(accentMaterial);
        }
    }
}
