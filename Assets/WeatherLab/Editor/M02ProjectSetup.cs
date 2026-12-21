using System;
using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using WeatherLab.XRPlayer.Diagnostics;

namespace WeatherLab.Editor
{
    public static class M02ProjectSetup
    {
        private const string Root = "Assets/WeatherLab";
        private const string MainScene = Root + "/Scenes/Game/Main.unity";
        private const string Rendering = Root + "/Settings/Rendering";
        private const string XrSettings = Root + "/Settings/XRGeneralSettings.asset";

        [MenuItem("Weather Lab/M02/Initialize Project", priority = 0)]
        public static void Initialize()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null &&
                !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(Root + "/Scenes/Game");
            EnsureFolder(Rendering);
            EditorSettings.serializationMode = SerializationMode.ForceText;
            ConfigurePlayer();
            ConfigureOpenXr();
            ConfigureRendering();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
                CreateMainScene();
            if (EditorBuildSettings.globalScenes.Length == 0)
                EditorBuildSettings.globalScenes = new[] { new EditorBuildSettingsScene(MainScene, true) };

            AssetDatabase.SaveAssets();
            Debug.Log("[WeatherLab M02] Project initialized.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Weather Lab VR";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "cz.weatherlab.vr");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });

            var settingsPath = "ProjectSettings/ProjectSettings.asset";
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath(settingsPath);
            if (settingsAssets.Length == 0)
                throw new InvalidOperationException("Could not load Player Settings.");
            var settings = new SerializedObject(settingsAssets[0]);
            var inputHandler = settings.FindProperty("activeInputHandler");
            if (inputHandler == null)
                throw new InvalidOperationException("Set Active Input Handling to Input System Package (New) in Player Settings.");
            inputHandler.intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureOpenXr()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget generalSettings))
            {
                generalSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XrSettings);
                if (generalSettings == null)
                {
                    generalSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(generalSettings, XrSettings);
                }

                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, generalSettings, true);
            }

            ConfigureOpenXrTarget(generalSettings, BuildTargetGroup.Standalone);
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                ConfigureOpenXrTarget(generalSettings, BuildTargetGroup.Android);
            else
                Debug.LogWarning("[WeatherLab M02] Android Build Support is missing. Install it and initialize again for Quest.");
            EditorUtility.SetDirty(generalSettings);
        }

        private static void ConfigureOpenXrTarget(XRGeneralSettingsPerBuildTarget general, BuildTargetGroup group)
        {
            if (!general.HasManagerSettingsForBuildTarget(group))
                general.CreateDefaultManagerSettingsForBuildTarget(group);

            var groupSettings = general.SettingsForBuildTarget(group);
            groupSettings.InitManagerOnStart = true;
            EditorUtility.SetDirty(groupSettings);

            var manager = general.ManagerSettingsForBuildTarget(group);
            if (!XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, group))
                throw new InvalidOperationException($"Could not assign OpenXR for {group}.");
            EditorUtility.SetDirty(manager);

            FeatureHelpers.RefreshFeatures(group);
            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXr == null)
                throw new InvalidOperationException($"OpenXR settings are missing for {group}.");

            openXr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            EnableFeature<OculusTouchControllerProfile>(openXr, group);
            if (group == BuildTargetGroup.Android)
            {
                EnableFeature<MetaQuestFeature>(openXr, group);
                EnableFeature<MetaQuestTouchPlusControllerProfile>(openXr, group);
            }

            EditorUtility.SetDirty(openXr);
        }

        private static void EnableFeature<T>(OpenXRSettings settings, BuildTargetGroup group) where T : OpenXRFeature
        {
            var feature = settings.GetFeature<T>();
            if (feature == null)
                throw new InvalidOperationException($"OpenXR feature {typeof(T).Name} is missing for {group}.");
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        private static void ConfigureRendering()
        {
            const string pipelinePath = Rendering + "/WeatherLabURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                const string rendererPath = Rendering + "/WeatherLabRenderer.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                    ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                    EditorUtility.SetDirty(renderer);
                }

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = false;
                pipeline.supportsCameraDepthTexture = false;
                pipeline.supportsCameraOpaqueTexture = false;
                pipeline.msaaSampleCount = 2;
                pipeline.shadowDistance = 15f;
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        private static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);

            var floor = CreateMaterial("Floor", new Color(0.20f, 0.25f, 0.31f));
            var wall = CreateMaterial("Wall", new Color(0.30f, 0.44f, 0.52f));
            CreateBlock("Station Floor", new Vector3(0, -0.1f, 0.25f), new Vector3(5, 0.2f, 4.5f), floor);
            CreateBlock("Terrace Floor", new Vector3(0, -0.1f, 4.5f), new Vector3(5, 0.2f, 4), floor);
            CreateBlock("Left Wall", new Vector3(-2.5f, 1.15f, 0.25f), new Vector3(0.16f, 2.3f, 4.5f), wall);
            CreateBlock("Right Wall", new Vector3(2.5f, 1.15f, 0.25f), new Vector3(0.16f, 2.3f, 4.5f), wall);
            CreateBlock("Left Door Frame", new Vector3(-1.5f, 1.15f, 2.5f), new Vector3(2, 2.3f, 0.16f), wall);
            CreateBlock("Right Door Frame", new Vector3(1.5f, 1.15f, 2.5f), new Vector3(2, 2.3f, 0.16f), wall);
            CreateBlock("Terrace Boundary", new Vector3(0, 0.45f, 6.5f), new Vector3(5, 0.9f, 0.15f), wall);

            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);

            CreateRig();
            if (!EditorSceneManager.SaveScene(scene, MainScene))
                throw new InvalidOperationException($"Could not save {MainScene}.");
        }

        private static void CreateRig()
        {
            var root = new GameObject("XR Origin");
            var offset = new GameObject("Camera Offset").transform;
            offset.SetParent(root.transform, false);
            offset.localPosition = Vector3.up * 1.65f;
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(offset, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.19f, 0.31f, 0.48f);
            ConfigurePose(cameraObject, "<XRHMD>", false);

            var rig = root.AddComponent<XROrigin>();
            rig.Origin = root;
            rig.Camera = camera;
            rig.CameraFloorOffsetObject = offset.gameObject;
            rig.CameraYOffset = 1.65f;
            rig.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            root.AddComponent<XrStartupReport>();

            var pressed = CreateMaterial("TriggerPressed", new Color(0.97f, 0.79f, 0.18f));
            CreateController(offset, "LeftHand", CreateMaterial("LeftController", new Color(0.12f, 0.7f, 0.95f)), pressed);
            CreateController(offset, "RightHand", CreateMaterial("RightController", new Color(0.95f, 0.32f, 0.12f)), pressed);
        }

        private static void CreateController(Transform parent, string hand, Material idle, Material pressed)
        {
            var controller = new GameObject(hand + " Controller");
            controller.transform.SetParent(parent, false);
            var binding = "<XRController>{" + hand + "}";
            ConfigurePose(controller, binding, true);

            var marker = CreateBlock("Tracking Marker", Vector3.zero, new Vector3(0.055f, 0.045f, 0.1f), idle);
            marker.transform.SetParent(controller.transform, false);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            var renderer = marker.GetComponent<Renderer>();
            renderer.enabled = false;
            controller.AddComponent<ControllerProbe>().Configure(renderer, idle, pressed, binding);
        }

        private static void ConfigurePose(GameObject target, string device, bool controller)
        {
            var driver = target.AddComponent<TrackedPoseDriver>();
            var position = controller ? "/devicePosition" : "/centerEyePosition";
            var rotation = controller ? "/deviceRotation" : "/centerEyeRotation";
            driver.positionInput = new InputActionProperty(new InputAction("Position",
                InputActionType.PassThrough, device + position, expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation",
                InputActionType.PassThrough, device + rotation, expectedControlType: "Quaternion"));
            driver.trackingStateInput = new InputActionProperty(new InputAction("Tracking State",
                InputActionType.PassThrough, device + "/trackingState", expectedControlType: "Integer"));
        }

        private static GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetPositionAndRotation(position, Quaternion.identity);
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            var path = Rendering + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Lit shader is missing.");
            material = new Material(shader);
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var separator = path.LastIndexOf('/');
            var parent = path.Substring(0, separator);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }

        [MenuItem("Weather Lab/M02/Build Windows PCVR")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/WeatherLabVR.exe");
        }

        [MenuItem("Weather Lab/M02/Build Quest APK")]
        public static void BuildQuest()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Quest/WeatherLabVR.apk");
        }

        private static void Build(BuildTarget target, string output)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) == null)
                throw new InvalidOperationException("Run Weather Lab > M02 > Initialize Project first.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException($"Select {target} in Build Profiles before building.");

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                target = target,
                locationPathName = output,
                options = BuildOptions.Development
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{target} build finished with {report.summary.result}.");
        }
    }
}
