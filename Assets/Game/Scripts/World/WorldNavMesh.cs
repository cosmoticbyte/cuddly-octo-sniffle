using System.Collections.Generic;
using SheruBhai.Vehicle;
using UnityEngine;
using UnityEngine.AI;

namespace SheruBhai.World
{
    // Builds a real runtime Unity NavMesh over Terrain, roads and static buildings so NPCs pathfind and avoid obstacles.
    public sealed class WorldNavMesh : MonoBehaviour
    {
        private NavMeshData navMeshData;
        private NavMeshDataInstance instance;
        public bool IsBuilt => instance.valid && navMeshData != null;

        public void Build(Transform worldContent)
        {
            Clear();
            if (worldContent == null) return;

            var markups = new List<NavMeshBuildMarkup>();
            foreach (var bike in worldContent.GetComponentsInChildren<MotorcycleController>(true))
            {
                markups.Add(new NavMeshBuildMarkup
                {
                    root = bike.transform,
                    ignoreFromBuild = true
                });
            }

            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(
                worldContent,
                ~0,
                NavMeshCollectGeometry.PhysicsColliders,
                0,
                markups,
                sources);

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.36f;
            settings.agentHeight = 1.9f;
            settings.agentSlope = 35f;
            settings.agentClimb = 0.35f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.28f;
            settings.overrideTileSize = true;
            settings.tileSize = 64;

            var bounds = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(296f, 20f, 296f));
            navMeshData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (navMeshData != null)
                instance = NavMesh.AddNavMeshData(navMeshData);
        }

        public void Clear()
        {
            if (instance.valid) NavMesh.RemoveNavMeshData(instance);
            instance = default;
            if (navMeshData != null) { Destroy(navMeshData); navMeshData = null; }
        }

        private void OnDestroy() => Clear();
    }
}
