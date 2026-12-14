using UnityEngine;

namespace SheruBhai.World
{
    public sealed class ModularTree : MonoBehaviour
    {
        public void Build(WorldDefinition palette)
        {
            if (transform.childCount > 0) return;
            WorldGeometry.Part(transform, "Trunk", new Vector3(0, 1.6f, 0), new Vector3(0.45f, 1.6f, 0.45f), palette.wood, true, PrimitiveType.Cylinder);
            var near = new Renderer[3];
            for (int i = 0; i < near.Length; i++)
                near[i] = WorldGeometry.Part(transform, "Neem canopy", new Vector3((i - 1) * 0.85f, 3.6f + i % 2 * 0.5f, 0),
                    new Vector3(2.9f, 2.5f, 2.9f), palette.foliage, false, PrimitiveType.Sphere).GetComponent<Renderer>();
            var far = WorldGeometry.Part(transform, "Far canopy", new Vector3(0, 3.9f, 0), new Vector3(4.1f, 2.8f, 3), palette.foliage, false, PrimitiveType.Cube).GetComponent<Renderer>();
            far.receiveShadows = false;
            WorldGeometry.Lod(gameObject, near, new[] { far }, 6f);
        }
    }
}
