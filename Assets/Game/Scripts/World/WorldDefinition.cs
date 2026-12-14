using System;
using SheruBhai.Economy;
using SheruBhai.NPC;
using UnityEngine;

namespace SheruBhai.World
{
    public enum SiteKind { House, TeaStall, Grocery, Garage, Temple, Market, FuelStation, BusStop, Well, Parking }
    [Serializable] public sealed class WorldSite
    {
        public string id, label;
        public SiteKind kind;
        public Vector3 position;
        public float yaw;
    }
    [CreateAssetMenu(menuName = "Sheru Bhai/World Definition")]
    public sealed class WorldDefinition : ScriptableObject
    {
        public string worldName = "Saanjh Valley";
        public int seed = 7319;
        public Vector3 spawn = new Vector3(0, 0.22f, -112);
        public Vector3 vehicleSpawn = new Vector3(2.7f, 0.09f, -106.5f);
        public GameObject housePrefab, treePrefab, motorcyclePrefab;
        public Material plaster, brick, roof, road, soil, foliage, wood, water, metal, emissive, terrainMaterial, sky;
        public TerrainLayer grassLayer, soilLayer;
        public AudioClip dayAmbience, nightAmbience;
        public ShopCatalog kiranaShop;
        public NpcDefinition[] npcs;
        public WorldSite[] sites;
        public void Validate()
        {
            if (housePrefab == null || treePrefab == null || motorcyclePrefab == null || plaster == null || brick == null || roof == null || road == null
                || soil == null || foliage == null || wood == null || water == null || metal == null || emissive == null
                || terrainMaterial == null || sky == null || grassLayer == null || soilLayer == null
                || dayAmbience == null || nightAmbience == null || kiranaShop == null
                || npcs == null || npcs.Length < 5 || sites == null)
                throw new InvalidOperationException("Saanjh world definition has missing prefab/material/TerrainLayer/audio/shop/NPC references.");
            kiranaShop.Validate();
            var npcIds = new System.Collections.Generic.HashSet<string>();
            foreach (var npc in npcs)
            {
                if (npc == null) throw new InvalidOperationException("Null NPC definition in world catalog.");
                npc.Validate();
                if (!npcIds.Add(npc.id)) throw new InvalidOperationException("Duplicate NPC ID: " + npc.id);
            }
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var site in sites)
                if (site == null || string.IsNullOrWhiteSpace(site.id) || !ids.Add(site.id)
                    || Mathf.Abs(site.position.x) >= 100 || Mathf.Abs(site.position.z) >= 130)
                    throw new InvalidOperationException("Invalid, duplicate or out-of-bounds world site.");
        }
        public static string RegionAt(Vector3 position) => position.z < -45 ? "Peepalgaon village" : position.z > 45 ? "Saanjh Bazaar" : "Village–town road";
        public static float HeightAt(float x, float z)
        {
            float edge = Mathf.Clamp01(Mathf.Max(Mathf.Abs(x) - 110f, Mathf.Abs(z) - 128f) / 28f);
            return Mathf.SmoothStep(0f, 1f, edge) * (4f + Mathf.PerlinNoise(x * 0.023f + 10, z * 0.023f + 10));
        }
    }
}
