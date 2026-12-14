using UnityEngine;
using UnityEngine.Rendering;

namespace SheruBhai.World
{
    public static class WorldGeometry
    {
        public static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            bool solid = true, PrimitiveType shape = PrimitiveType.Cube, bool fixedGeometry = true)
        {
            var obj = GameObject.CreatePrimitive(shape); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localScale = size;
            var renderer = obj.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            if (!solid)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var collider = obj.GetComponent<Collider>(); collider.enabled = false;
                if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            }
            obj.isStatic = fixedGeometry;
            return obj;
        }
        public static void Label(Transform parent, string text, Vector3 position, float size = 0.14f, float yaw = 0)
        {
            var obj = new GameObject("Sign: " + text, typeof(TextMesh)); obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position; obj.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var mesh = obj.GetComponent<TextMesh>(); mesh.text = text; mesh.fontSize = 48; mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter; mesh.alignment = TextAlignment.Center;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); mesh.color = new Color(0.96f, 0.86f, 0.62f);
            obj.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
            obj.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        public static void Lod(GameObject root, Renderer[] near, Renderer[] far, float size)
        {
            var group = root.AddComponent<LODGroup>(); group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.12f, near), new LOD(0.025f, far) });
            group.localReferencePoint = Vector3.up * size * 0.5f; group.size = size;
        }
    }
}
