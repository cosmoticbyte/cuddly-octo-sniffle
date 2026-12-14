using System;
using System.IO;
using SheruBhai.World;
using SheruBhai.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SheruBhai.Editor
{
    public static class WorldSceneTools
    {
        public const string ScenePath = "Assets/Game/Scenes/SaanjhValley.unity";
        [MenuItem("Sheru Bhai/World/Materialize Terrain and World Scene")]
        public static void Materialize() => Prepare(false);
        [MenuItem("Sheru Bhai/World/Bake Native Occlusion")]
        public static void BakeOcclusion() => Prepare(true);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Sunrise")]
        private static void Sunrise() => SetHour(6f);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Noon")]
        private static void Noon() => SetHour(12f);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Midnight")]
        private static void Midnight() => SetHour(0f);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Clear")]
        private static void Clear() => SetWeather(WeatherKind.Clear);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Haze")]
        private static void Haze() => SetWeather(WeatherKind.Haze);
        [MenuItem("Sheru Bhai/World/Play Mode QA/Overcast")]
        private static void Overcast() => SetWeather(WeatherKind.Overcast);
        private static WorldEnvironment PlayingEnvironment()
        {
            if (!Application.isPlaying || GameManager.Instance == null)
                throw new InvalidOperationException("Enter Play Mode and load Saanjh Valley first.");
            var environment = UnityEngine.Object.FindFirstObjectByType<WorldEnvironment>();
            if (environment == null || environment.Weather == null) throw new InvalidOperationException("Saanjh environment has not initialized.");
            return environment;
        }
        private static void SetHour(float hour)
        {
            var environment = PlayingEnvironment(); GameManager.Instance.World.Restore(hour); environment.Apply(hour);
        }
        private static void SetWeather(WeatherKind kind)
        {
            PlayingEnvironment().Weather.SetWeather(kind);
            Debug.Log("Weather target: " + kind + ". Visual transition takes up to 35 seconds of unpaused play.");
        }
        private static void Prepare(bool bake)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode before materializing the world.");
            var active = SceneManager.GetActiveScene();
            var previous = bake ? EditorSceneManager.GetSceneManagerSetup() : null;
            if (bake)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    throw new BuildFailedException("Occlusion bake cancelled; working scenes preserved.");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var open = SceneManager.GetSceneAt(i);
                    if (string.IsNullOrEmpty(open.path) || open.isDirty)
                        throw new BuildFailedException("Save all open scenes, including untitled scenes, before baking occlusion.");
                }
                previous = EditorSceneManager.GetSceneManagerSetup();
            }
            Scene scene = default;
            bool closeAfter = false;
            try
            {
                if (bake) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                else
                {
                    scene = SceneManager.GetSceneByPath(ScenePath);
                    if (!scene.IsValid() || !scene.isLoaded)
                    {
                        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                        closeAfter = true;
                    }
                }
                SceneManager.SetActiveScene(scene);
                WorldBootstrap builder = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<WorldBootstrap>(out var candidate)) builder = candidate;
                if (builder == null) throw new BuildFailedException("SaanjhValley scene is missing its world root.");
                builder.Build((prefab, parent) => (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent));
                var terrain = builder.Content.GetComponentInChildren<Terrain>();
                if (terrain == null || terrain.GetComponent<TerrainCollider>() == null)
                    throw new BuildFailedException("World requires real Terrain and TerrainCollider.");
                if (!AssetDatabase.Contains(terrain.terrainData))
                {
                    Directory.CreateDirectory("Assets/Game/Art/Terrain"); AssetDatabase.Refresh();
                    string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Game/Art/Terrain/SaanjhTerrain.asset");
                    AssetDatabase.CreateAsset(terrain.terrainData, path);
                }
                foreach (var renderer in builder.Content.GetComponentsInChildren<Renderer>(true))
                {
                    if (!renderer.gameObject.isStatic) continue;
                    var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                    string label = renderer.name.ToLowerInvariant();
                    if (label.Contains("wall") || label.Contains("embankment") || label == "temple exterior") flags |= StaticEditorFlags.OccluderStatic;
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                }
                var area = builder.GetComponent<OcclusionArea>();
                if (area == null) area = builder.gameObject.AddComponent<OcclusionArea>();
                area.center = new Vector3(0, 8, 0); area.size = new Vector3(288, 24, 288); area.isViewVolume = true;
                EditorUtility.SetDirty(builder); EditorUtility.SetDirty(terrain.terrainData);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene)) throw new BuildFailedException("Could not save materialized world scene.");
                if (bake)
                {
                    StaticOcclusionCulling.smallestOccluder = 3f;
                    StaticOcclusionCulling.smallestHole = 0.5f;
                    StaticOcclusionCulling.backfaceThreshold = 100f;
                    if (!StaticOcclusionCulling.Compute()) throw new BuildFailedException("Native occlusion bake failed or was cancelled.");
                    if (!EditorSceneManager.SaveScene(scene)) throw new BuildFailedException("Could not save occlusion data references.");
                    Debug.Log("[Sheru Bhai] Native occlusion computed. Inspect Scene view and profile on device; commit generated scene/Terrain/occlusion assets after review.");
                }
                else Debug.Log("[Sheru Bhai] World geometry/Terrain materialized and saved. Native occlusion is a separate explicit bake.");
            }
            finally
            {
                if (bake) EditorSceneManager.RestoreSceneManagerSetup(previous);
                else
                {
                    if (closeAfter && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
                    if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
                }
            }
        }
    }

    public sealed class WorldTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Game/Art/Textures/World/", StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = true; importer.isReadable = false; importer.sRGBTexture = true;
            importer.maxTextureSize = 256; importer.wrapMode = TextureWrapMode.Repeat;
            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true; android.maxTextureSize = 256;
            android.format = TextureImporterFormat.ETC2_RGB4; android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
        }
    }
}
