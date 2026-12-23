using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;
using WeatherLab.Station;

namespace WeatherLab.Editor
{
    public static class StationBuild
    {
        const string ScenePath = "Assets/WeatherLab/Scenes/Game/Station.unity";

        [MenuItem("Weather Lab/Run 03/PCVR")]
        public static void PCVR()=>BuildVR(BuildTarget.StandaloneWindows64,"Builds/Run03/PCVR/WeatherLabVR.exe");

        [MenuItem("Weather Lab/Run 03/Quest")]
        public static void Quest()
        {
            EditorUserBuildSettings.buildAppBundle=false;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            BuildVR(BuildTarget.Android,"Builds/Run03/Quest/WeatherLab.apk");
        }
        static void VerifyShaders()
        {
            foreach(var name in new[]{"Observatory","WindowFilm","MenuVR","RoomDepth"})
            {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/WeatherLab/Station/Resources/"+name+".shader");
                if(!shader || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Run 03 shader failed: "+name);
            }
        }
        static void BuildVR(BuildTarget target,string path)
        {
            if(EditorUserBuildSettings.activeBuildTarget!=target)throw new InvalidOperationException("Switch build target to "+target);
            M02ProjectSetup.Initialize();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},target=target,locationPathName=path});
            VerifyShaders();
            if(result.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException(result.summary.result.ToString());
        }
        [MenuItem("Weather Lab/Run 03/Desktop")]
        public static void Windows()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                    Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
                var go = new GameObject("Weather Lab • Jezero");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
                go.AddComponent<StationDemo>();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
                if (!Application.isBatchMode) EditorSceneManager.CloseScene(scene,true);
            }
            string folder = Environment.GetEnvironmentVariable("WEATHERLAB_BUILD") ?? "Builds/v0.5.0/Desktop";
            Directory.CreateDirectory(folder);
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            bool original = xr != null && xr.InitManagerOnStart;
            var manager = xr == null ? null : xr.Manager;
            var loaders = manager == null ? null : new List<XRLoader>(manager.activeLoaders);
            var mode = PlayerSettings.fullScreenMode;
            string version = PlayerSettings.bundleVersion;
            int width = PlayerSettings.defaultScreenWidth, height = PlayerSettings.defaultScreenHeight;
            try
            {
                // Leave the baseline PCVR and Android configurations intact.
                if (xr != null) xr.InitManagerOnStart = false;
                if (manager != null && !manager.TrySetLoaders(new List<XRLoader>()))
                    throw new InvalidOperationException("Failed to prepare desktop XR settings.");
                PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
                PlayerSettings.bundleVersion = "0.5.0";
                PlayerSettings.defaultScreenWidth = 1440;
                PlayerSettings.defaultScreenHeight = 810;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.StandaloneWindows64,
                    locationPathName = Path.Combine(folder,"WeatherLab.exe")
                });
                VerifyShaders();
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Station build failed: "+report.summary.result);
            }
            finally
            {
                if (xr != null) xr.InitManagerOnStart = original;
                PlayerSettings.fullScreenMode = mode;
                PlayerSettings.bundleVersion = version;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                if (manager != null)
                {
                    if (!manager.TrySetLoaders(loaders))
                        throw new InvalidOperationException("Failed to restore PCVR loaders.");
                    EditorUtility.SetDirty(manager);
                    EditorUtility.SetDirty(xr);
                    AssetDatabase.SaveAssetIfDirty(xr);
                }
            }
        }
    }
}
