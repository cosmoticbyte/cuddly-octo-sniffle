using System.Collections.Generic;
using SheruBhai.Interaction;
using UnityEngine;

namespace SheruBhai.World
{
    // Prefab-owned, reusable openable 8 x 8 m house shell. No solid cube blocking the interior.
    public sealed class ModularBuilding : MonoBehaviour
    {
        public void Build(WorldDefinition palette, string title)
        {
            if (transform.Find("Building shell") != null) return;
            var shell = new GameObject("Building shell").transform; shell.SetParent(transform, false);
            var walls = new List<Renderer>();
            walls.Add(Box(shell, "Back wall", new Vector3(0, 1.6f, 4), new Vector3(8, 3.2f, 0.22f), palette.plaster).GetComponent<Renderer>());
            foreach (int side in new[] {-1, 1})
            {
                walls.Add(Box(shell, "Side wall", new Vector3(side * 4, 1.6f, 0), new Vector3(0.22f, 3.2f, 8), palette.plaster).GetComponent<Renderer>());
                walls.Add(Box(shell, "Front pier", new Vector3(side * 2.5f, 1.6f, -4), new Vector3(3, 3.2f, 0.22f), palette.brick).GetComponent<Renderer>());
                Box(shell, "Window shutter", new Vector3(side * 2.5f, 1.8f, -4.14f), new Vector3(1.2f, 1, 0.12f), palette.wood);
            }
            walls.Add(Box(shell, "Entrance lintel", new Vector3(0, 2.85f, -4), new Vector3(2, 0.7f, 0.22f), palette.plaster).GetComponent<Renderer>());
            walls.Add(Box(shell, "Roof slab", new Vector3(0, 3.3f, 0), new Vector3(8.5f, 0.24f, 8.5f), palette.roof).GetComponent<Renderer>());
            // Floor is level with paths, not a tall unwalkable plinth.
            Box(shell, "Floor", new Vector3(0, 0.015f, 0), new Vector3(8, 0.03f, 8), palette.soil);
            Box(shell, "Roof water tank", new Vector3(2.3f, 3.95f, 1.8f), new Vector3(1.1f, 0.6f, 1.1f), palette.metal, true, PrimitiveType.Cylinder);
            var hinge = new GameObject("House entrance"); hinge.transform.SetParent(transform, false); hinge.transform.localPosition = new Vector3(-0.88f, 0, -4.12f);
            var pivot = new GameObject("Hinged leaf").transform; pivot.SetParent(hinge.transform, false);
            Box(pivot, "Timber door", new Vector3(0.88f, 1.22f, 0), new Vector3(1.76f, 2.44f, 0.12f), palette.wood, true, PrimitiveType.Cube, false);
            var door = hinge.AddComponent<DoorInteractable>(); door.leaf = pivot; door.displayName = title;
            door.swingClearance = 2.2f;
            door.localPromptPoint = new Vector3(0.88f, 1.1f, 0);
            WorldGeometry.Label(shell, title, new Vector3(0, 2.9f, -4.16f), 0.065f);
            var notice = Box(transform, "House information", new Vector3(0, 1.25f, 3.78f), new Vector3(1, 0.65f, 0.1f), palette.wood).AddComponent<InfoInteractable>();
            notice.localPromptPoint = Vector3.zero; notice.displayName = title; notice.kind = InformationKind.Noticeboard;
            notice.lines = new[] { "You can enter and explore this original house. Property ownership arrives in a later phase." };
            // Walls remain as colliders at every LOD; far proxy never seals the physical doorway.
            var all = GetComponentsInChildren<Renderer>();
            var far = Box(transform, "Far shell proxy", new Vector3(0, 1.65f, 0), new Vector3(8, 3.3f, 8), palette.plaster, false).GetComponent<Renderer>();
            WorldGeometry.Lod(gameObject, all, new[] { far }, 8.5f);
            if (Application.isPlaying) StaticBatchingUtility.Combine(shell.gameObject);
        }
        private static GameObject Box(Transform root, string name, Vector3 pos, Vector3 size, Material mat, bool solid = true,
            PrimitiveType shape = PrimitiveType.Cube, bool fixedGeometry = true) => WorldGeometry.Part(root, name, pos, size, mat, solid, shape, fixedGeometry);
    }
}
