// Batch-mode build entry points: Unity -batchmode -executeMethod BuildTools.Web (or .Linux, .Setup).
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildTools
{
    const string Scene = "Assets/Scenes/Main.unity";

    [MenuItem("Userland/Setup project")]
    public static void Setup()
    {
        if (!File.Exists(Scene))
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(s, Scene);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        PlayerSettings.companyName = "Benny Fields";
        PlayerSettings.productName = "Userland";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.template = "APPLICATION:Minimal";
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        // The C++ runtime records its source file paths; map the local Unity install to a neutral name so
        // no machine-specific folder (such as a home directory) ends up inside the published build.
        PlayerSettings.SetAdditionalIl2CppArgs($"--compiler-flags=-ffile-prefix-map={EditorApplication.applicationContentsPath}=/unity/Data");
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
    }

    static void Build(BuildTarget target, string path)
    {
        Setup();
        var opts = new BuildPlayerOptions { scenes = new[] { Scene }, target = target, locationPathName = path, options = BuildOptions.None };
        var r = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"BUILD {target}: {r.summary.result} {r.summary.totalSize} bytes, {r.summary.totalErrors} errors");
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    public static void Web() => Build(BuildTarget.WebGL, "../build/web");
    public static void Linux() => Build(BuildTarget.StandaloneLinux64, "../build/linux/Userland.x86_64");
}
