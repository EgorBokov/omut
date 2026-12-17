using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;

public static class OmutBuild {
    public const string ScenePath = "Assets/Scenes/Omut.unity";
    [MenuItem("Omut/Prepare scene")]
    public static void Setup() {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            throw new System.OperationCanceledException("Scene setup cancelled");
        PlayerSettings.companyName = "DAIVER";
        PlayerSettings.productName = "Omut";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.daiver.omut");
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var input=settings.FindProperty("activeInputHandler");
        if(input!=null){input.intValue=0;settings.ApplyModifiedPropertiesWithoutUndo();}
        if(!File.Exists(ScenePath)) {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        var game=EditorSceneManager.OpenScene(ScenePath);
        if(!Object.FindAnyObjectByType<OmutGame>()){
            new GameObject("Omut",typeof(Camera),typeof(AudioListener),typeof(OmutGame));
            EditorSceneManager.SaveScene(game);
        }
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("OMUT Win "+BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64));
    }
    [MenuItem("Omut/Build macOS")]
    public static void Mac()=>Build(BuildTarget.StandaloneOSX,"Builds/macOS/Omut.app");
    [MenuItem("Omut/Build Windows")]
    public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Omut.exe");
    static void Build(BuildTarget target,string path) {
        Setup();
        if(target==BuildTarget.StandaloneOSX)EditorUserBuildSettings.SetPlatformSettings("OSXUniversal","Architecture","x64arm64");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var result=BuildPipeline.BuildPlayer(new[]{ScenePath},path,target,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new System.Exception("Player build failed");
#if UNITY_EDITOR_OSX
        if(target==BuildTarget.StandaloneOSX){
            // Sign the final universal binaries after Unity has combined the slices.
            foreach(var args in new[]{"--force --deep --sign - ", "--verify --deep --strict "})
                using(var signer=System.Diagnostics.Process.Start("/usr/bin/codesign",args+path)){
                    signer.WaitForExit();
                    if(signer.ExitCode!=0)throw new System.Exception("codesign failed for "+path);
                }
        }
#endif
        Debug.Log("OMUT BUILT "+path);
    }
}
