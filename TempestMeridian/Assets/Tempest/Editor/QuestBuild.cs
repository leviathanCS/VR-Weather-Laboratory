using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Tempest.Editor
{
    public static class QuestBuild
    {
        public const string ScenePath = "Assets/Scenes/TempestMeridian.unity";
        const BuildTargetGroup Group = BuildTargetGroup.Android;

        [MenuItem(GameTitle.Name+"/Configure Quest")]
        public static void Configure()
        {
            PlayerSettings.companyName="Cirrus Studio";
            PlayerSettings.productName=GameTitle.Name;
            PlayerSettings.bundleVersion=GameTitle.Version;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Tempest/Icon.png");
            if(icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{ icon },IconKind.Any);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"studio.cirrus.tempestworks");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry=AndroidApplicationEntry.GameActivity;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)32;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth=1600;
            PlayerSettings.defaultScreenHeight=1000;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;

            if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,out XRGeneralSettingsPerBuildTarget map) || !map)
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                map=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(map,"Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,map,true);
            }
            if(!map.HasManagerSettingsForBuildTarget(Group)) map.CreateDefaultManagerSettingsForBuildTarget(Group);
            var general=map.SettingsForBuildTarget(Group);
            general.InitManagerOnStart=true;
            var manager=general.Manager;
            if(!manager.activeLoaders.Any(l=>l is OpenXRLoader) &&
               !XRPackageMetadataStore.AssignLoader(manager,typeof(OpenXRLoader).FullName,Group))
                throw new BuildFailedException("Could not register OpenXR.");
            EditorUtility.SetDirty(map); EditorUtility.SetDirty(general); EditorUtility.SetDirty(manager);

            FeatureHelpers.RefreshFeatures(Group);
            var config=OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            config.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            config.foveatedRenderingApi=OpenXRSettings.BackendFovationApi.SRPFoveation;
            var peripheral=config.GetFeature<FoveatedRenderingFeature>();
            if(!peripheral)throw new BuildFailedException("Missing OpenXR foveation feature.");
            peripheral.enabled=true;
            var settings=new SerializedObject(peripheral);
            settings.FindProperty("useEyeTracking").boolValue=false;
            settings.FindProperty("m_EnableDynamicFoveation").boolValue=true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(peripheral);
            if(!peripheral.enabled||peripheral.UseEyeTracking||!peripheral.DynamicFoveationEnabled)
                throw new BuildFailedException("Unexpected XR rendering configuration.");
            config.latencyOptimization=OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
            PlayerSettings.Android.bundleVersionCode=21;
            var quest=config.GetFeature<MetaQuestFeature>();
            quest.enabled=true;
            quest.ForceRemoveInternetPermission=true;
            var so=new SerializedObject(quest);
            var list=so.FindProperty("targetDevices");
            for(int i=0;i<list.arraySize;i++)
            {
                var item=list.GetArrayElementAtIndex(i);
                var dev=item.FindPropertyRelative("manifestName").stringValue;
                item.FindPropertyRelative("enabled").boolValue=dev=="quest2" || dev=="eureka" || dev=="quest3" || dev=="quest3s" || dev=="cambria";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            var touch=config.GetFeature<OculusTouchControllerProfile>();
            var plus=config.GetFeature<MetaQuestTouchPlusControllerProfile>();
            touch.enabled=plus.enabled=true;
            EditorUtility.SetDirty(touch); EditorUtility.SetDirty(plus);
            EditorUtility.SetDirty(config); EditorUtility.SetDirty(quest);
            var pipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            GraphicsSettings.defaultRenderPipeline=pipeline;
            QualitySettings.renderPipeline=pipeline;
            CreateMaterial("Enamel","Universal Render Pipeline/Lit");
            CreateMaterial("Signal","Universal Render Pipeline/Unlit");
            if(!File.Exists(ScenePath)) CreateScene();
            EditorBuildSettings.scenes=new[] { new EditorBuildSettingsScene(ScenePath,true) };
            AssetDatabase.SaveAssets();
            Debug.Log(GameTitle.Name+" • OpenXR, Quest, Oculus Touch and Touch Plus configured.");
        }

        static void CreateMaterial(string name,string shader)
        {
            string path="Assets/Tempest/Resources/"+name+".mat";
            if(File.Exists(path)) return;
            var material=new Material(Shader.Find(shader));
            if(material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness",.18f);
            AssetDatabase.CreateAsset(material,path);
        }

        static void CreateScene()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var rig=new GameObject("Tracking origin");
            var eye=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
            eye.tag="MainCamera";
            eye.transform.SetParent(rig.transform,false);
            eye.transform.localPosition=new Vector3(0,1.6f,0);
            eye.transform.localRotation=Quaternion.Euler(22,0,0);
            var camera=eye.GetComponent<Camera>();
            camera.nearClipPlane=.03f; camera.farClipPlane=120; camera.fieldOfView=74;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Art.ColorOf("99DDF7");
            var light=new GameObject("Sun",typeof(Light)).GetComponent<Light>();
            light.type=LightType.Directional; light.shadows=LightShadows.Hard;
            light.transform.rotation=Quaternion.Euler(46,34,0);
            light.shadowBias=.06f; light.shadowNormalBias=.27f; light.shadowStrength=.64f;
            var game=new GameObject(GameTitle.Name).AddComponent<Station>();
            game.Eye=camera; game.Sun=light;
            EditorSceneManager.SaveScene(scene,ScenePath);
        }

        [MenuItem(GameTitle.Name+"/Build Quest APK")]
        public static void Build()
        {
            Configure();
            AtlasChecks.Run();
            MeridianChecks.Run(); ForecastChecks.Run(); PhenomenaChecks.Run(); RouteSimulationChecks.Run();
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            BuildPlayer(BuildTarget.Android,"Builds/"+GameTitle.FileName+".apk");
        }

        [MenuItem(GameTitle.Name+"/Build Mac preview")]
        public static void Mac()
        {
            PlayerSettings.productName=GameTitle.Name;
            PlayerSettings.bundleVersion=GameTitle.Version;
            AtlasChecks.Run();
            MeridianChecks.Run(); ForecastChecks.Run(); PhenomenaChecks.Run(); RouteSimulationChecks.Run();
            // Keep the preview compact by omitting unused framework implementation code.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone,ManagedStrippingLevel.High);
            string app="Builds/"+GameTitle.FileName+".app";
            BuildPlayer(BuildTarget.StandaloneOSX,app);
            #if UNITY_EDITOR_OSX
            FinishMacPreview(app);
            #endif
        }

        #if UNITY_EDITOR_OSX
        // Keep the title in the Dock and Unity player, and make the executable safe to unzip on other platforms.
        static void FinishMacPreview(string app)
        {
            string file=Path.Combine(app,"Contents/Info.plist");
            var plist=new System.Xml.XmlDocument { XmlResolver=null };
            // Mono emits an empty internal subset for Apple's external DTD, which plutil rejects.
            var options=new System.Xml.XmlReaderSettings { DtdProcessing=System.Xml.DtdProcessing.Ignore, XmlResolver=null };
            using(var input=System.Xml.XmlReader.Create(file,options))plist.Load(input);
            var dict=plist.SelectSingleNode("/plist/dict");
            System.Xml.XmlNode Property(string key)
            {
                var value=dict.SelectSingleNode("key[.='"+key+"']/following-sibling::*[1]");
                if(value!=null)return value;
                dict.AppendChild(plist.CreateElement("key")).InnerText=key;
                return dict.AppendChild(plist.CreateElement("string"));
            }
            var executable=Property("CFBundleExecutable");
            var bin=Path.Combine(app,"Contents/MacOS");
            if(executable.InnerText!=GameTitle.FileName)
            {
                string before=Path.Combine(bin,executable.InnerText),after=Path.Combine(bin,GameTitle.FileName);
                if(File.Exists(after))File.Replace(before,after,null);
                else File.Move(before,after);
                executable.InnerText=GameTitle.FileName;
            }
            Property("CFBundleDisplayName").InnerText=GameTitle.Name;
            Property("CFBundleName").InnerText=GameTitle.Name;
            Property("CFBundleGetInfoString").InnerText=GameTitle.Name+" — "+GameTitle.Subtitle;
            plist.Save(file);
            void Run(string program,string arguments)
            {
                var info=new System.Diagnostics.ProcessStartInfo(program,arguments){UseShellExecute=false};
                using(var process=System.Diagnostics.Process.Start(info))
                {
                    process.WaitForExit();
                    if(process.ExitCode!=0)throw new BuildFailedException(program+" failed for "+app);
                }
            }
            Run("/usr/bin/plutil","-lint \""+file+"\"");
            Run("/usr/bin/codesign","--force --deep --sign - --timestamp=none \""+app+"\"");
            Run("/usr/bin/codesign","--verify --deep --strict \""+app+"\"");
        }
        #endif

        static void BuildPlayer(BuildTarget target,string path)
        {
            Directory.CreateDirectory("Builds");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                target=target, scenes=new[]{ ScenePath }, locationPathName=path, options=BuildOptions.None });
            if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
            Debug.Log(GameTitle.Name+" • "+path+" ready.");
        }
    }
}
