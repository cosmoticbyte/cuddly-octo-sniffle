using System;
using System.Collections.Generic;
using SheruBhai.Interaction;
using SheruBhai.Mission;
using SheruBhai.NPC;
using SheruBhai.Player;
using UnityEngine;
using UnityEngine.AI;

namespace SheruBhai.World
{
    [DefaultExecutionOrder(-500)]
    public sealed class WorldBootstrap : MonoBehaviour
    {
        [SerializeField] private WorldDefinition definition;
        [SerializeField] private Transform content;
        private TerrainData ownedTerrain;
        private readonly List<Renderer> bulbs = new List<Renderer>();
        public WorldDefinition Definition => definition;
        public Transform Content => content;
        public Terrain Terrain { get; private set; }
        public WorldNavMesh NavMeshHost { get; private set; }
        public MissionMarkerHost MissionMarker { get; private set; }
        private void Awake()
        {
            Build();
            Physics.SyncTransforms();
            BuildRuntimeNavMeshAndNpcs();
            MissionMarker = GetComponent<MissionMarkerHost>();
            if (MissionMarker == null) MissionMarker = gameObject.AddComponent<MissionMarkerHost>();
            MissionMarker.Initialize(definition.emissive);
            var cameraObject = new GameObject("Main Camera", typeof(UnityEngine.Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(transform, false); cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<UnityEngine.Camera>(); camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 60; camera.farClipPlane = 230; camera.useOcclusionCulling = true;
            var player = Resources.Load<PlayerDefinition>("PlayerDefinition");
            if (player == null || player.prefab == null) throw new InvalidOperationException("Player prefab is missing.");
            Instantiate(player.prefab, definition.spawn, Quaternion.identity, transform);
            Physics.SyncTransforms();
        }
        private void BuildRuntimeNavMeshAndNpcs()
        {
            NavMeshHost = GetComponent<WorldNavMesh>();
            if (NavMeshHost == null) NavMeshHost = gameObject.AddComponent<WorldNavMesh>();
            NavMeshHost.Build(content);

            if (transform.Find("WorldNpcs") != null || definition.npcs == null) return;
            var npcRoot = new GameObject("WorldNpcs").transform;
            npcRoot.SetParent(transform, false);
            foreach (var npcDef in definition.npcs)
            {
                if (npcDef == null) continue;
                var npcObj = new GameObject(npcDef.npcName + " — " + npcDef.role, typeof(NavMeshAgent), typeof(CapsuleCollider), typeof(NpcController));
                npcObj.transform.SetParent(npcRoot, false);
                var startPos = npcDef.schedule != null && npcDef.schedule.Length > 0 ? npcDef.schedule[0].position : Vector3.zero;
                npcObj.transform.position = startPos;
                npcObj.GetComponent<NpcController>().Initialize(npcDef);
            }
        }
        public void Build(Func<GameObject, Transform, GameObject> instantiatePrefab = null)
        {
            if (definition == null) definition = Resources.Load<WorldDefinition>("World/SaanjhValley");
            if (definition == null) throw new InvalidOperationException("Missing Saanjh Valley world definition.");
            definition.Validate();
            if (content != null) { Terrain = content.GetComponentInChildren<Terrain>(); return; }
            content = new GameObject("WorldContent").transform; content.SetParent(transform, false);
            var staticBatch = new GameObject("StaticWorldBatch").transform; staticBatch.SetParent(content, false);
            BuildTerrain();
            Roads(staticBatch);
            Motorcycle(instantiatePrefab);
            foreach (var site in definition.sites) Site(site, instantiatePrefab);
            Phase6MissionProps();
            FarmsAndWater(staticBatch);
            Vegetation(instantiatePrefab);
            for (int z = -120; z <= 120; z += 24) StreetLight(staticBatch, z % 48 == 0 ? -6 : 6, z);
            Sign("PEEPALGAON\nSaanjh Bazaar 190 m north", new Vector3(-5.4f, 0, -116));
            Sign("SAANJH BAZAAR\nBus stop / Kirana / Garage", new Vector3(-6, 0, 45));
            Sign("Peepalgaon south\nKeep left / Slow near homes", new Vector3(6, 0, -42), 180);
            // Segmented rural boundary fence follows the edge hills, rather than a giant box wall.
            foreach (int side in new[] { -1, 1 }) for (int along = -140; along <= 140; along += 10)
            {
                float hx = WorldDefinition.HeightAt(side * 146, along);
                float hz = WorldDefinition.HeightAt(along, side * 146);
                Part(staticBatch, "Rural boundary fence", new Vector3(side * 146, hx + 1f, along), new Vector3(0.18f, 3.5f, 10), definition.wood);
                Part(staticBatch, "Rural boundary fence", new Vector3(along, hz + 1f, side * 146), new Vector3(10, 3.5f, 0.18f), definition.wood);
            }
            if (Application.isPlaying) StaticBatchingUtility.Combine(staticBatch.gameObject);
            var sunObject = new GameObject("Saanjh dynamic sun", typeof(Light)); sunObject.transform.SetParent(content, false);
            var sun = sunObject.GetComponent<Light>(); sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50, -32, 0); sun.intensity = 1.2f;
            if (!Application.isPlaying)
            {
                RenderSettings.skybox = definition.sky; RenderSettings.sun = sun;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.64f, 0.68f, 0.72f);
                RenderSettings.ambientEquatorColor = new Color(0.48f, 0.44f, 0.37f);
                RenderSettings.ambientGroundColor = new Color(0.25f, 0.23f, 0.18f);
            }
            var environment = content.gameObject.AddComponent<WorldEnvironment>(); environment.sun = sun; environment.definition = definition;
            environment.nightBulbs = bulbs.ToArray();
            Physics.SyncTransforms();
        }
        private GameObject Part(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool solid = true,
            PrimitiveType shape = PrimitiveType.Cube, bool fixedGeometry = true) => WorldGeometry.Part(parent, name, pos, size, mat, solid, shape, fixedGeometry);
        private Transform Root(string name, Vector3 position, float yaw = 0)
        {
            var root = new GameObject(name).transform; root.SetParent(content, false); root.localPosition = position;
            root.localRotation = Quaternion.Euler(0, yaw, 0); return root;
        }
        private void BuildTerrain()
        {
            var data = new TerrainData { name = "SaanjhTerrain", heightmapResolution = 129, size = new Vector3(320, 12, 320), alphamapResolution = 128, baseMapResolution = 256 };
            var heights = new float[129, 129];
            for (int z = 0; z < 129; z++) for (int x = 0; x < 129; x++)
                heights[z, x] = (0.15f + WorldDefinition.HeightAt(x * 2.5f - 160, z * 2.5f - 160)) / 12f;
            data.SetHeights(0, 0, heights); data.terrainLayers = new[] { definition.grassLayer, definition.soilLayer };
            var splat = new float[128, 128, 2];
            for (int z = 0; z < 128; z++) for (int x = 0; x < 128; x++)
            {
                float wx = x * 320f / 127 - 160, wz = z * 320f / 127 - 160;
                float soil = Mathf.Abs(wx) < 10 || (wz < -45 && Mathf.Abs(wx) < 85) || (wz > 45 && Mathf.Abs(wx) < 60) ? 0.75f : 0.08f;
                splat[z, x, 0] = 1 - soil; splat[z, x, 1] = soil;
            }
            data.SetAlphamaps(0, 0, splat);
            var obj = UnityEngine.Terrain.CreateTerrainGameObject(data); obj.name = "Saanjh Unity Terrain";
            obj.transform.SetParent(content, false); obj.transform.localPosition = new Vector3(-160, -0.15f, -160);
            Terrain = obj.GetComponent<Terrain>(); Terrain.materialTemplate = definition.terrainMaterial;
            Terrain.drawInstanced = true; Terrain.heightmapPixelError = 8; Terrain.basemapDistance = 80;
            Terrain.detailObjectDistance = 40; Terrain.detailObjectDensity = 0.35f;
            if (Application.isPlaying) ownedTerrain = data;
        }
        private void Roads(Transform batch)
        {
            Part(batch, "Connected village-to-town road", new Vector3(0, 0.035f, 0), new Vector3(8, 0.07f, 256), definition.road);
            Part(batch, "Village dirt lane", new Vector3(0, 0.025f, -95), new Vector3(170, 0.05f, 5), definition.soil);
            Part(batch, "Town market road", new Vector3(0, 0.04f, 85), new Vector3(110, 0.08f, 7), definition.road);
            for (int z = -120; z <= 120; z += 8)
                Part(batch, "Road centre dash", new Vector3(0, 0.078f, z), new Vector3(0.12f, 0.008f, 2.5f), definition.plaster, false);
            foreach (int side in new[] { -1, 1 })
                Part(batch, "Town pavement", new Vector3(side * 6, 0.055f, 85), new Vector3(3, 0.11f, 80), definition.soil);
        }
        private void Motorcycle(Func<GameObject, Transform, GameObject> factory)
        {
            var bike = factory != null ? factory(definition.motorcyclePrefab, content) : Instantiate(definition.motorcyclePrefab, content);
            bike.name = "Raahi 125 motorcycle";
            bike.transform.localPosition = definition.vehicleSpawn;
            bike.transform.localRotation = Quaternion.identity;
        }
        private void Site(WorldSite site, Func<GameObject, Transform, GameObject> factory)
        {
            var root = Root(site.id + " — " + site.label, site.position, site.yaw);
            if (Mathf.Abs(site.position.x) > 5)
                Part(content, "Approach: " + site.id, new Vector3(site.position.x * 0.5f, 0.02f, site.position.z),
                    new Vector3(Mathf.Abs(site.position.x), 0.04f, 2.2f), definition.soil);
            if (site.kind == SiteKind.House || site.kind == SiteKind.Grocery)
            {
                var prefab = factory != null ? factory(definition.housePrefab, root) : Instantiate(definition.housePrefab, root);
                prefab.transform.localPosition = Vector3.zero; prefab.transform.localRotation = Quaternion.identity;
                prefab.GetComponent<ModularBuilding>().Build(definition, site.id == "village.house.w0" ? "Sheru's Home" : site.label);
                if (site.kind == SiteKind.Grocery)
                {
                    var counter = Part(root, "Kirana shop counter", new Vector3(0, 0.5f, 1), new Vector3(2.8f, 1, 0.8f), definition.wood).AddComponent<ShopCatalogInteractable>();
                    counter.catalog = definition.kiranaShop; counter.displayName = site.label; counter.localPromptPoint = Vector3.up * 0.45f;
                    Part(root, "Produce sacks", new Vector3(1.0f, 1.15f, 1f), new Vector3(0.5f, 0.45f, 0.5f), definition.soil, false, PrimitiveType.Sphere);
                }
                else if (site.id == "village.house.w0")
                {
                    // Sheru's village home: functional charpai bed (sleep) and earthen water matka (freshen up).
                    var bed = Part(root, "Sheru home charpai bed", new Vector3(1.9f, 0.32f, 1.9f), new Vector3(1.1f, 0.55f, 2.0f), definition.wood);
                    Part(root, "Bed pillow", new Vector3(1.9f, 0.65f, 2.55f), new Vector3(0.75f, 0.14f, 0.38f), definition.plaster, false);
                    var sleep = bed.AddComponent<HomeBedInteractable>();
                    sleep.actionKind = HomeActionKind.SleepBed; sleep.displayName = "Home Charpai"; sleep.localPromptPoint = Vector3.up * 0.5f;

                    var matka = Part(root, "Home water pitcher", new Vector3(-2.1f, 0.55f, 2.3f), new Vector3(0.65f, 0.85f, 0.65f), definition.brick, true, PrimitiveType.Cylinder);
                    var freshen = matka.AddComponent<HomeBedInteractable>();
                    freshen.actionKind = HomeActionKind.HomeFreshenUp; freshen.displayName = "Home Matka"; freshen.localPromptPoint = Vector3.up * 0.5f;
                    WorldGeometry.Label(root, "SLEEP & REST\nInside Sheru's Home", new Vector3(0, 2.45f, -4.22f), 0.05f);
                }
            }
            else if (site.kind == SiteKind.TeaStall || site.kind == SiteKind.Market)
            {
                Stall(root, Vector3.zero, site.kind == SiteKind.TeaStall ? "tea" : "rice", site.kind == SiteKind.TeaStall ? 10 : 45);
                WorldGeometry.Label(root, site.label, new Vector3(0, 2.4f, -1.65f), 0.08f);
                if (site.kind == SiteKind.TeaStall) RouteBoard(root, new Vector3(2.4f, 0, -1.8f), true);
                else { Stall(root, new Vector3(5, 0, 0), "water", 20); Stall(root, new Vector3(-5, 0, 0), "tea", 10); }
            }
            else if (site.kind == SiteKind.Garage)
            {
                Part(root, "Garage slab", new Vector3(0, 0.025f, 0), new Vector3(12, 0.05f, 10), definition.soil);
                Part(root, "Garage back", new Vector3(0, 1.8f, 5), new Vector3(12, 3.6f, 0.25f), definition.brick);
                foreach (int side in new[] {-1, 1}) Part(root, "Garage wall", new Vector3(side * 6, 1.8f, 0), new Vector3(0.25f, 3.6f, 10), definition.plaster);
                Part(root, "Garage roof", new Vector3(0, 3.7f, 0), new Vector3(12.5f, 0.2f, 10.5f), definition.roof);
                var point = Part(root, "Workbench interaction", new Vector3(0, 0.6f, 3.8f), new Vector3(2, 1.2f, 0.7f), definition.metal).AddComponent<InfoInteractable>();
                point.displayName = "Raahi workshop"; point.localPromptPoint = Vector3.up * 0.4f; point.kind = InformationKind.Noticeboard;
                point.lines = new[] { "Raahi 125 workshop bay. Your motorcycle is parked by the Peepalgaon village road; workshop repairs come in a later phase." };
                WorldGeometry.Label(root, site.label, new Vector3(0, 3.2f, -5.1f), 0.11f);
                for (int i = 0; i < 3; i++) Part(root, "Tyre stack", new Vector3(4, 0.2f + i * 0.3f, 3), new Vector3(0.8f, 0.14f, 0.8f), definition.metal, true, PrimitiveType.Cylinder);
            }
            else if (site.kind == SiteKind.Temple)
            {
                Part(root, "Temple plinth", new Vector3(0, 0.1f, 0), new Vector3(7, 0.2f, 7), definition.soil);
                Part(root, "Temple exterior", new Vector3(0, 1.8f, 0.8f), new Vector3(4, 3.2f, 3.5f), definition.plaster);
                for (int i = 0; i < 4; i++) Part(root, "Stepped shikhara", new Vector3(0, 3.6f + i * 0.45f, 0.8f), new Vector3(3 - i * 0.6f, 0.45f, 3 - i * 0.6f), definition.brick);
                Part(root, "Temple exterior entrance recess", new Vector3(0, 1.25f, -1), new Vector3(1.5f, 2.1f, 0.04f), definition.wood, false);
                Part(root, "Flag pole", new Vector3(0, 6, 0.8f), new Vector3(0.05f, 1.5f, 0.05f), definition.metal, false);
                Part(root, "Plain terracotta flag", new Vector3(0.4f, 6.5f, 0.8f), new Vector3(0.7f, 0.35f, 0.025f), definition.brick, false);
                WorldGeometry.Label(root, site.label + " — exterior", new Vector3(0, 0.6f, -3.1f), 0.07f);
            }
            else if (site.kind == SiteKind.Well)
            {
                Part(root, "Well rim", new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.45f, 1.7f), definition.brick, true, PrimitiveType.Cylinder);
                Part(root, "Protected drinking-water point", new Vector3(0, 0.92f, 0), new Vector3(1.4f, 0.02f, 1.4f), definition.water, false, PrimitiveType.Cylinder);
                var refill = root.gameObject.AddComponent<RefillInteractable>(); refill.displayName = site.label;
                refill.localPromptPoint = Vector3.up; // collider children resolve to this parent.
                Part(root, "Hand pump", new Vector3(1.1f, 0.65f, 0), new Vector3(0.15f, 1.3f, 0.15f), definition.metal);
            }
            else if (site.kind == SiteKind.FuelStation)
            {
                Part(root, "Fuel forecourt", new Vector3(0, 0.035f, 0), new Vector3(16, 0.07f, 14), definition.soil);
                Part(root, "Fuel canopy", new Vector3(0, 4, 0), new Vector3(14, 0.3f, 11), definition.roof);
                foreach (int side in new[] {-1,1}) Part(root, "Canopy pillar", new Vector3(side * 6, 2, 3.8f), new Vector3(0.35f, 4, 0.35f), definition.metal);
                for (int i = -1; i <= 1; i += 2)
                {
                    var pump = Part(root, "Unbranded fuel pump", new Vector3(i * 3, 0.8f, 0), new Vector3(0.8f, 1.6f, 0.6f), definition.plaster).AddComponent<InfoInteractable>();
                    pump.displayName = "Saanjh fuel point"; pump.localPromptPoint = Vector3.zero;
                    pump.lines = new[] { "Fuel-station landmark. Vehicle fuel transactions are not enabled before the vehicle phase." };
                }
                WorldGeometry.Label(root, site.label, new Vector3(0, 3.8f, -5.6f), 0.13f);
            }
            else if (site.kind == SiteKind.BusStop)
            {
                Part(root, "Bus shelter roof", new Vector3(0, 2.7f, 0), new Vector3(5, 0.18f, 2.5f), definition.roof);
                foreach (int side in new[] {-1,1}) Part(root, "Bus shelter post", new Vector3(side * 2.2f, 1.3f, 0.9f), new Vector3(0.15f, 2.6f, 0.15f), definition.metal);
                Part(root, "Bus bench", new Vector3(0, 0.48f, 0.5f), new Vector3(3.4f, 0.15f, 0.6f), definition.wood);
                RouteBoard(root, new Vector3(3, 0, -0.8f), false);
                WorldGeometry.Label(root, site.label, new Vector3(0, 2.4f, -1.35f), 0.09f);
            }
            else if (site.kind == SiteKind.Parking)
            {
                Part(root, "Parking area", new Vector3(0, 0.025f, 0), new Vector3(22, 0.05f, 16), definition.road);
                for (int i = -4; i <= 4; i++) Part(root, "Parking stripe", new Vector3(i * 2.2f, 0.055f, 0), new Vector3(0.09f, 0.01f, 6), definition.plaster, false);
                WorldGeometry.Label(root, "PARKING", new Vector3(0, 0.2f, 7.6f), 0.12f);
            }
        }
        private void Shop(Transform root, Vector3 position, string item, int price)
        {
            var counter = Part(root, item + " counter", position, new Vector3(2.6f, 1, 0.75f), definition.wood).AddComponent<ShopInteractable>();
            counter.itemId = counter.itemName = item; counter.price = price; counter.localPromptPoint = Vector3.up * 0.4f;
            Part(root, "Produce sacks", position + new Vector3(0.9f, 0.7f, 0), new Vector3(0.5f, 0.45f, 0.5f), definition.soil, false, PrimitiveType.Sphere);
        }
        private void Stall(Transform root, Vector3 offset, string item, int price)
        {
            Shop(root, offset + Vector3.up * 0.5f, item, price);
            foreach (int side in new[] {-1,1}) Part(root, "Stall post", offset + new Vector3(side * 1.6f, 1.2f, 0.9f), new Vector3(0.1f, 2.4f, 0.1f), definition.wood);
            Part(root, "Stall awning", offset + new Vector3(0, 2.5f, 0), new Vector3(3.6f, 0.12f, 3), definition.roof);
        }
        private void RouteBoard(Transform parent, Vector3 local, bool starts)
        {
            var board = Part(parent, "Route mission board", local + Vector3.up * 1.1f, new Vector3(1.2f, 1.5f, 0.12f), definition.wood).AddComponent<TravelMissionInteractable>();
            board.startsRoute = starts; board.definition = Resources.Load<MissionDefinition>("Missions/VillageTownRoute");
            board.localPromptPoint = Vector3.zero;
            WorldGeometry.Label(parent, starts ? "Town errand\nUSE to accept" : "Errand report\nUSE to finish", local + new Vector3(0, 1.2f, -0.08f), 0.045f);
        }
        private void Phase6MissionProps()
        {
            // Mission 1 (Village Delivery): Neem House 3 porch delivery box
            var deliveryBox = Part(content, "Neem House 3 Delivery Drop", new Vector3(16.8f, 0.45f, -69f), new Vector3(1.1f, 0.85f, 1.0f), definition.wood);
            var deliveryObj = deliveryBox.AddComponent<MissionObjectiveInteractable>();
            deliveryObj.displayName = "Neem House 3 Porch";
            deliveryObj.missionId = "saanjh.mission.village_delivery";
            deliveryObj.objectiveId = "deliver_ration";
            deliveryObj.actionPrompt = "Deliver Ration Sack (Village Delivery)";
            deliveryObj.localPromptPoint = Vector3.up * 0.55f;

            // Mission 2 (Mechanic Job): Bazaar spare parts crate near Saanjh Bus Stop / Garage lane
            var partsCrate = Part(content, "Raahi Spare Parts Crate", new Vector3(20.5f, 0.45f, 58f), new Vector3(1.2f, 0.85f, 1.0f), definition.metal);
            var partsObj = partsCrate.AddComponent<MissionObjectiveInteractable>();
            partsObj.displayName = "Spare Parts Crate";
            partsObj.missionId = "saanjh.mission.mechanic_job";
            partsObj.objectiveId = "collect_parts";
            partsObj.actionPrompt = "Collect Clutch & Spanner Kit (Mechanic Job)";
            partsObj.localPromptPoint = Vector3.up * 0.55f;

            // Mission 2 (Mechanic Job): Repair bay tool station inside Raahi Garage
            var repairBay = Part(content, "Garage Repair Tool Station", new Vector3(45.2f, 0.6f, 68.2f), new Vector3(1.6f, 1.15f, 0.9f), definition.metal);
            var repairObj = repairBay.AddComponent<MissionObjectiveInteractable>();
            repairObj.displayName = "Garage Repair Bay";
            repairObj.missionId = "saanjh.mission.mechanic_job";
            repairObj.objectiveId = "repair_workbench";
            repairObj.actionPrompt = "Complete Bike Service at Workbench (Mechanic Job)";
            repairObj.localPromptPoint = Vector3.up * 0.6f;

            // Mission 3 (Town Errand): Saanjh Haat spice parcel pickup counter
            var spiceCounter = Part(content, "Saanjh Haat Spice Parcel Counter", new Vector3(-19.6f, 0.55f, 87.6f), new Vector3(1.4f, 1.0f, 0.9f), definition.brick);
            var spiceObj = spiceCounter.AddComponent<MissionObjectiveInteractable>();
            spiceObj.displayName = "Saanjh Haat Spice Stall";
            spiceObj.missionId = "saanjh.mission.town_errand";
            spiceObj.objectiveId = "collect_spices";
            spiceObj.actionPrompt = "Pick Up Spice Parcel for Kamla Chachi (Town Errand)";
            spiceObj.localPromptPoint = Vector3.up * 0.55f;
        }
        private void FarmsAndWater(Transform batch)
        {
            foreach (int side in new[] {-1,1})
            {
                var farm = new GameObject("Working field plots").transform;
                farm.SetParent(batch, false); farm.localPosition = new Vector3(side * 63, 0, -63);
                Part(farm, "Tilled soil", new Vector3(0, 0.025f, 0), new Vector3(30, 0.05f, 35), definition.soil);
                for (int row = -6; row <= 6; row++)
                    Part(farm, "Crop row", new Vector3(row * 2, 0.22f, 0), new Vector3(0.5f, 0.44f, 32), definition.foliage, false);
            }
            var pond = new GameObject("Fenced irrigation tank").transform;
            pond.SetParent(batch, false); pond.localPosition = new Vector3(-80, 0, 0);
            Part(pond, "Tank bed", new Vector3(0, 0.1f, 0), new Vector3(17, 0.2f, 13), definition.brick);
            Part(pond, "Shallow water", new Vector3(0, 0.22f, 0), new Vector3(16, 0.04f, 12), definition.water, false);
            foreach (int side in new[] {-1,1})
            {
                Part(pond, "Tank safety rail", new Vector3(side * 8.5f, 0.7f, 0), new Vector3(0.15f, 1.4f, 13), definition.wood);
                Part(pond, "Tank safety rail", new Vector3(0, 0.7f, side * 6.5f), new Vector3(17, 1.4f, 0.15f), definition.wood);
            }
        }
        private void Vegetation(Func<GameObject, Transform, GameObject> factory)
        {
            var random = new System.Random(definition.seed);
            for (int i = 0; i < 54; i++)
            {
                float x, z;
                if (i < 18) { x = i % 2 == 0 ? -12 : 12; z = -40 + (i / 2) * 10; }
                else { x = (i % 2 == 0 ? -1 : 1) * (92 + random.Next(16)); z = -120 + random.Next(244); }
                var tree = factory != null ? factory(definition.treePrefab, content) : Instantiate(definition.treePrefab, content);
                tree.name = "Neem / roadside tree"; tree.transform.localPosition = new Vector3(x, WorldDefinition.HeightAt(x, z), z);
                tree.transform.localRotation = Quaternion.Euler(0, random.Next(360), 0);
                tree.GetComponent<ModularTree>().Build(definition);
            }
        }
        private void StreetLight(Transform batch, float x, float z)
        {
            var poleRoot = new GameObject("Street light pole").transform;
            poleRoot.SetParent(batch, false); poleRoot.localPosition = new Vector3(x, 0, z);
            Part(poleRoot, "Pole", new Vector3(0, 2.5f, 0), new Vector3(0.12f, 5, 0.12f), definition.metal);
            Part(poleRoot, "Lamp arm", new Vector3(-Mathf.Sign(x) * 0.55f, 4.8f, 0), new Vector3(1.2f, 0.1f, 0.1f), definition.metal);
            // Night bulb remains outside static batch so day/night renderer toggle stays dynamic.
            var bulbRoot = Root("Street light bulb", new Vector3(x, 0, z));
            bulbs.Add(Part(bulbRoot, "Night bulb", new Vector3(-Mathf.Sign(x), 4.7f, 0), new Vector3(0.4f, 0.12f, 0.25f), definition.emissive, false, PrimitiveType.Cube, false).GetComponent<Renderer>());
        }
        private void Sign(string label, Vector3 position, float yaw = 0)
        {
            var root = Root("Road sign", position, yaw);
            Part(root, "Sign post", new Vector3(0, 1.2f, 0), new Vector3(0.12f, 2.4f, 0.12f), definition.metal);
            Part(root, "Sign board", new Vector3(0, 2.1f, 0), new Vector3(3.6f, 1.1f, 0.12f), definition.foliage);
            WorldGeometry.Label(root, label, new Vector3(0, 2.1f, -0.07f), 0.055f);
        }
        private void OnDestroy() { if (ownedTerrain != null) Destroy(ownedTerrain); }
    }
}
