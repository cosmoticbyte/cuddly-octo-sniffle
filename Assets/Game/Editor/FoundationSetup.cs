using System;
using System.IO;
using SheruBhai.Core;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SheruBhai.Editor
{
    [InitializeOnLoad]
    public static class FoundationSetup
    {
        private const string PipelinePath = "Assets/Game/Settings/MobileURP.asset";
        private const string RendererPath = "Assets/Game/Settings/MobileRenderer.asset";
        private static readonly string[] SceneNames = { "Bootstrap", "MainMenu", "TestArea", "SaanjhValley" };
        static FoundationSetup() { EditorApplication.delayCall += FirstImport; }
        private static void FirstImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (SessionState.GetBool("SheruBhai.Foundation.Configured", false)) return;
            Configure();
            SessionState.SetBool("SheruBhai.Foundation.Configured", true);
        }

        [MenuItem("Sheru Bhai/Foundation/Apply Project Configuration")]
        public static void Configure()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "MobileRenderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "MobileURP";
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 0.9f;
            pipeline.shadowDistance = 35f;
            pipeline.shadowCascadeCount = 1;
            // URP 17 exposes these getters publicly but the setters are internal.
            var pipelineSettings = new SerializedObject(pipeline);
            pipelineSettings.FindProperty("m_MainLightRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
            pipelineSettings.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.Disabled;
            pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.useSRPBatcher = true;
            const string lowPath = "Assets/Game/Settings/MobileLowURP.asset";
            var lowPipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(lowPath);
            if (lowPipeline == null)
            {
                lowPipeline = UnityEngine.Object.Instantiate(pipeline);
                AssetDatabase.CreateAsset(lowPipeline, lowPath);
            }
            EditorUtility.CopySerialized(pipeline, lowPipeline);
            lowPipeline.name = "MobileLowURP";
            lowPipeline.renderScale = 0.8f;
            lowPipeline.shadowDistance = 20f;
            EditorUtility.SetDirty(lowPipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int originalQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = i == 0 ? lowPipeline : pipeline;
                QualitySettings.vSyncCount = 0;
                QualitySettings.shadowDistance = i == 0 ? 20f : 35f;
                QualitySettings.lodBias = i == 0 ? 0.7f : 1f;
                QualitySettings.maximumLODLevel = 0;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                QualitySettings.skinWeights = SkinWeights.TwoBones;
            }
            QualitySettings.SetQualityLevel(originalQuality, false);
            PlayerSettings.companyName = "Sheru Bhai Studio";
            PlayerSettings.productName = "Sheru Bhai";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sherubhai.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            ConfigureInput();
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.1f;
            Physics.defaultSolverIterations = 6;
            Physics.defaultSolverVelocityIterations = 1;
            Physics.defaultContactOffset = 0.01f;
            Physics.autoSyncTransforms = false;
            Physics.reuseCollisionCallbacks = true;
            var scenes = new EditorBuildSettingsScene[SceneNames.Length];
            for (int i = 0; i < SceneNames.Length; i++)
                scenes[i] = new EditorBuildSettingsScene("Assets/Game/Scenes/" + SceneNames[i] + ".unity", true);
            EditorBuildSettings.scenes = scenes;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssets();
            Debug.Log("[Sheru Bhai] Foundation settings applied. Input backend changes may require an Editor restart. Run Validate Foundation next.");
        }
        private static void ConfigureInput()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) throw new InvalidOperationException("Unity Player settings asset not available.");
            var settings = new SerializedObject(assets[0]);
            var input = settings.FindProperty("activeInputHandler");
            if (input == null) throw new InvalidOperationException("Cannot find activeInputHandler in this Unity version.");
            input.intValue = 1; // Input System only, including the UI module.
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("Sheru Bhai/Foundation/Switch To Android")]
        public static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return;
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Android switch failed. Install Android Build Support, SDK/NDK and OpenJDK in Unity Hub.");
        }
        [MenuItem("Sheru Bhai/Foundation/Validate Foundation")]
        public static void Validate()
        {
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new BuildFailedException("URP is not configured. Apply Project Configuration.");
            if (Resources.Load<FoundationSettings>("FoundationSettings") == null)
                throw new BuildFailedException("Missing FoundationSettings.");
            var player = Resources.Load<PlayerDefinition>("PlayerDefinition");
            if (player == null || player.prefab == null || player.prefab.GetComponent<PlayerAvatar>() == null
                || player.prefab.GetComponent<PlayerMotor>() == null || player.prefab.GetComponent<PlayerMotor>().Settings == null)
                throw new BuildFailedException("PlayerDefinition must reference a wired player prefab and movement settings.");
            var world = Resources.Load<WorldDefinition>("World/SaanjhValley");
            if (world == null) throw new BuildFailedException("Missing Saanjh world definition.");
            world.Validate();
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            if (playerSettings.FindProperty("activeInputHandler").intValue != 1)
                throw new BuildFailedException("Input System only must be enabled.");
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown
                || !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                throw new BuildFailedException("Landscape-only orientation is required.");
            for (int i = 0; i < SceneNames.Length; i++)
            {
                string expected = "Assets/Game/Scenes/" + SceneNames[i] + ".unity";
                if (!File.Exists(expected) || EditorBuildSettings.scenes.Length <= i
                    || !EditorBuildSettings.scenes[i].enabled || EditorBuildSettings.scenes[i].path != expected)
                    throw new BuildFailedException("Missing, disabled or incorrectly ordered scene: " + expected);
            }
            Debug.Log("[Sheru Bhai] Foundation asset/build-scene validation passed (not a runtime/device test).");
        }
        [MenuItem("Sheru Bhai/Foundation/Build Development APK")]
        public static void BuildAndroid()
        {
            Configure();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch To Android first, allow the Editor to finish reimporting, then build again. Batch mode: pass -buildTarget Android.");
            Validate();
            Directory.CreateDirectory("Builds");
            WorldSceneTools.Materialize();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Array.ConvertAll(EditorBuildSettings.scenes, scene => scene.path),
                target = BuildTarget.Android,
                locationPathName = "Builds/SheruBhai-Development.apk",
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android build failed: " + report.summary.result);
        }
    }

    public sealed class FoundationBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report)
        {
            FoundationSetup.Validate();
            if (report.summary.platform != BuildTarget.Android) return;
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP
                || PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android requires IL2CPP and ARM64.");
        }
    }
}
