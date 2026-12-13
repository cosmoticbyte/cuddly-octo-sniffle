using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ApnaShehar.Core;
using ApnaShehar.Player;
using ApnaShehar.UI;

namespace ApnaShehar.EditorTools
{
    /// <summary>
    /// Builds the first playable blockout scene (Phase 1 / Step 6 of the master
    /// plan): ground, road, basic Indian-town buildings, trees, directional
    /// light, player with third-person controller + camera and mobile controls.
    ///
    /// Menu: Apna Shehar / Step 2 - Build Test Scene
    /// </summary>
    public static class TestSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/TestArea/TestArea.unity";
        private const string MaterialFolder = "Assets/_Project/Art/Materials";

        [MenuItem("Apna Shehar/Step 2 - Build Test Scene")]
        public static void BuildTestScene()
        {
            // Applies input handling + Android settings first (idempotent).
            AndroidProjectConfigurator.Configure();
            WarnIfNoRenderPipelineAssigned();

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EnsureFolder(MaterialFolder);

            BuildLightingEnvironment();
            BuildGroundAndRoad();
            BuildBuildingsAndTrees();
            BuildPlayerAndCamera();
            BuildSystems();

            var saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("[TestSceneBuilder] Failed to save scene at " + ScenePath);
                return;
            }

            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();

            Debug.Log($"[TestSceneBuilder] Test scene built and saved:\n  {ScenePath}\n" +
                      "Press Play: WASD/arrows + hold right mouse to look (editor) or use " +
                      "the on-screen joystick/buttons. See README.md.");
        }

        // --- world ------------------------------------------------------------

        private static void BuildLightingEnvironment()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(52f, -32f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.45f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.19f);
        }

        private static void BuildGroundAndRoad()
        {
            var environment = NewGroup("Environment");

            // Ground plane (200 x 200 m).
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(environment, false);
            ground.transform.localScale = new Vector3(20f, 1f, 20f);
            ground.GetComponent<Renderer>().sharedMaterial =
                LoadOrCreateMaterial("M_Ground", new Color(0.25f, 0.31f, 0.20f));

            // Main road running north-south.
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road_Main";
            road.transform.SetParent(environment, false);
            road.transform.position = new Vector3(0f, 0.05f, 0f);
            road.transform.localScale = new Vector3(8f, 0.1f, 160f);
            road.GetComponent<Renderer>().sharedMaterial =
                LoadOrCreateMaterial("M_Road", new Color(0.10f, 0.10f, 0.11f));
        }

        private static void BuildBuildingsAndTrees()
        {
            var buildingsGroup = NewGroup("Buildings");
            var treesGroup = NewGroup("Trees");

            var buildingMaterials = new[]
            {
                LoadOrCreateMaterial("M_Building_A", new Color(0.76f, 0.63f, 0.46f)), // sandstone
                LoadOrCreateMaterial("M_Building_B", new Color(0.66f, 0.55f, 0.50f)),
                LoadOrCreateMaterial("M_Building_C", new Color(0.55f, 0.61f, 0.66f)),
                LoadOrCreateMaterial("M_Building_D", new Color(0.71f, 0.51f, 0.41f))
            };
            var heights = new[] { 7f, 10f, 6f, 12f };

            // Rows of simple blockout buildings on both sides of the road.
            int index = 0;
            for (float z = -60f; z <= 60f; z += 24f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float height = heights[index % heights.Length];
                    var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    building.name = $"Building_{index:00}";
                    building.transform.SetParent(buildingsGroup, false);
                    building.transform.position = new Vector3(side * 13f, height * 0.5f, z);
                    building.transform.localScale = new Vector3(10f, height, 14f);
                    building.GetComponent<Renderer>().sharedMaterial =
                        buildingMaterials[index % buildingMaterials.Length];
                    index++;
                }
            }

            var trunk = LoadOrCreateMaterial("M_Trunk", new Color(0.35f, 0.25f, 0.15f));
            var foliage = LoadOrCreateMaterial("M_Foliage", new Color(0.18f, 0.42f, 0.18f));

            var treeSpots = new[]
            {
                new Vector3(7.5f, 0f, -45f),
                new Vector3(-7.5f, 0f, -15f),
                new Vector3(7.5f, 0f, 25f),
                new Vector3(-7.5f, 0f, 55f)
            };

            for (int i = 0; i < treeSpots.Length; i++)
            {
                var tree = new GameObject($"Tree_{i:00}");
                tree.transform.SetParent(treesGroup, false);
                tree.transform.position = treeSpots[i];

                var trunkPart = GameObject.CreatePrimitive(PrimitiveType.Cube);
                trunkPart.name = "Trunk";
                trunkPart.transform.SetParent(tree.transform, false);
                trunkPart.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                trunkPart.transform.localScale = new Vector3(0.4f, 3f, 0.4f);
                trunkPart.GetComponent<Renderer>().sharedMaterial = trunk;

                var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                leaves.name = "Foliage";
                leaves.transform.SetParent(tree.transform, false);
                leaves.transform.localPosition = new Vector3(0f, 4.4f, 0f);
                leaves.transform.localScale = new Vector3(4f, 3.4f, 4f);
                leaves.GetComponent<Renderer>().sharedMaterial = foliage;
            }
        }

        private static void BuildPlayerAndCamera()
        {
            // --- Player ---
            var player = new GameObject("Player");
            player.transform.position = new Vector3(6f, 0.1f, -25f);

            var controller = player.AddComponent<CharacterController>();
            controller.center = new Vector3(0f, 1f, 0f);
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            // Visual capsule (mesh child; the CharacterController does collision).
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 1f, 0f);
            visual.GetComponent<Renderer>().sharedMaterial =
                LoadOrCreateMaterial("M_Player", new Color(0.15f, 0.35f, 0.75f));

            player.AddComponent<PlayerInputHandler>();
            player.AddComponent<PlayerMovement>();

            // --- Camera ---
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(6f, 3f, -32f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.1f;
            cameraObject.AddComponent<AudioListener>();

            var follow = cameraObject.AddComponent<PlayerCameraFollow>();
            follow.Target = player.transform;
        }

        private static void BuildSystems()
        {
            var systems = new GameObject("GameSystems");
            systems.AddComponent<GameBootstrapper>();

            // Bootstrapper creates GameManager + MobileControls at runtime;
            // add MobileControls here too so designers can see it in the hierarchy.
            if (MobileControls.Instance == null)
                new GameObject("MobileControls").AddComponent<MobileControls>();
        }

        // --- helpers ----------------------------------------------------------

        private static Transform NewGroup(string name)
        {
            var group = new GameObject(name);
            return group.transform;
        }

        private static Material LoadOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";

            Shader desired = DesiredLitShader();
            if (desired == null)
            {
                Debug.LogError("[TestSceneBuilder] No suitable lit shader found " +
                               "(neither URP Lit nor Standard available).");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                // Self-heal: if the material was created for the other pipeline
                // (e.g. before a URP asset was assigned), upgrade it on re-run.
                if (material.shader != desired)
                {
                    material.shader = desired;
                    material.color = color;
                    EditorUtility.SetDirty(material);
                }

                return material;
            }

            material = new Material(desired) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>
        /// Picks the lit shader that matches the ACTIVE render pipeline so the
        /// blockout never renders magenta: URP Lit when a pipeline asset is
        /// assigned, built-in Standard otherwise. Re-running Step 2 after
        /// assigning a URP asset upgrades all existing materials automatically.
        /// </summary>
        private static Shader DesiredLitShader()
        {
            bool urpActive = GraphicsSettings.currentRenderPipeline != null;

            Shader shader = urpActive
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");

            if (shader == null)
            {
                shader = urpActive
                    ? Shader.Find("Standard")
                    : Shader.Find("Universal Render Pipeline/Lit");
            }

            return shader;
        }

        private static void WarnIfNoRenderPipelineAssigned()
        {
            if (GraphicsSettings.currentRenderPipeline != null) return;

            Debug.LogWarning(
                "[TestSceneBuilder] No Scriptable Render Pipeline asset is assigned. " +
                "The scene will render with the built-in pipeline, and URP materials " +
                "would appear magenta. To enable URP (once):\n" +
                "  1. Project window → right-click → Create → Rendering → " +
                "\"URP Pipeline Asset (with Universal Renderer)\".\n" +
                "  2. Edit → Project Settings → Graphics → assign that asset to the " +
                "render pipeline slot.\n" +
                "  3. Re-run \"Apna Shehar → Step 2 - Build Test Scene\" — blockout " +
                "materials are upgraded to URP Lit automatically.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = path.Substring(0, path.LastIndexOf('/'));
            string leaf = path.Substring(path.LastIndexOf('/') + 1);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void AddSceneToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
