using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Сборка Android APK из командной строки / GitHub Actions: -executeMethod MiamiAndroidBuild.Build</summary>
public static class MiamiAndroidBuild
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Miami/Prepare project (scene + settings)")]
    public static void Prepare()
    {
        // пустая сцена: всё остальное создаёт GameBootstrap при запуске
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        PlayerSettings.companyName = "andresok";
        PlayerSettings.productName = "Miami Life";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.andresok.miamilife");
        PlayerSettings.colorSpace = ColorSpace.Gamma;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.stripEngineCode = false;      // JsonUtility/рефлексия — без сюрпризов
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        AlwaysInclude("Standard", "Skybox/Procedural", "Diffuse", "Legacy Shaders/Diffuse", "GUI/Text Shader", "Sprites/Default");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    static void AlwaysInclude(params string[] names)
    {
        var gs = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
        if (gs == null) return;
        var so = new SerializedObject(gs);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (var n in names)
        {
            var sh = Shader.Find(n);
            if (sh == null) { Debug.LogWarning("Шейдер не найден: " + n); continue; }
            bool have = false;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { have = true; break; }
            if (have) continue;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
        }
        so.ApplyModifiedProperties();
    }

    public static void Build()
    {
        Prepare();
        Directory.CreateDirectory("build/Android");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "build/Android/MiamiLife.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Android build failed: " + report.summary.result + " / " + report.summary.totalErrors + " errors");
            throw new Exception("Miami Life Android build failed");
        }
        Debug.Log("APK ready: " + Path.GetFullPath(options.locationPathName));
    }
}
