using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

/// <summary>
/// Editor helpers: registers the game scenes in Build Settings, makes sure required shaders ship in builds,
/// generates prefabs, repairs scene files, and applies Android VR player settings.
/// </summary>
[InitializeOnLoad]
public static class ClueQuestEditor
{
    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Chapter1_Museum.unity",
        "Assets/Scenes/Chapter2_SecurityOffice.unity",
        "Assets/Scenes/Chapter3_CCTV.unity"
    };

    static ClueQuestEditor() { EditorApplication.delayCall += AutoSetup; }

    static void AutoSetup()
    {
        try { RegisterScenes(); EnsureShaders(); } catch (System.Exception e) { Debug.LogWarning("[ClueQuest] setup: " + e.Message); }
        try
        {
            if (!File.Exists("Assets/Prefabs/Clue_BrokenGlass.prefab") && !EditorApplication.isPlayingOrWillChangePlaymode) GeneratePrefabs();
        }
        catch (System.Exception e) { Debug.LogWarning("[ClueQuest] prefab generation skipped: " + e.Message); }
    }

    static void RegisterScenes()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var p in ScenePaths) if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

static void EnsureShaders()
    {
        var gs = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
        if (gs == null) return;
        var so = new SerializedObject(gs);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        if (arr == null) return;
        bool changed = false;

        // Unity's internal GUI text shader is marked DontSave and breaks player builds.
        Shader editorOnlyTextShader = Shader.Find("GUI/Text Shader");
        if (editorOnlyTextShader != null)
        {
            for (int i = arr.arraySize - 1; i >= 0; i--)
            {
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue != editorOnlyTextShader) continue;
                int oldSize = arr.arraySize;
                arr.DeleteArrayElementAtIndex(i);
                if (arr.arraySize == oldSize) arr.DeleteArrayElementAtIndex(i);
                changed = true;
            }
        }

        foreach (var n in new[] { "Standard", "Sprites/Default", "UI/Default", "Legacy Shaders/Diffuse" })
        {
            var sh = Shader.Find(n);
            if (sh == null) continue;
            bool has = false;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
            if (has) continue;
            arr.arraySize++;
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            changed = true;
        }
        if (changed)
        {
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }

    // ------------------------------------------------------------------ prefabs
    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void SavePrefab(GameObject go, string name)
    {
        EnsureFolder("Assets/Prefabs"); EnsureFolder("Assets/Materials/Generated"); EnsureFolder("Assets/Textures/Generated"); EnsureFolder("Assets/Models/Generated");
        int i = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            foreach (var m in mats)
            {
                if (m == null || EditorUtility.IsPersistent(m)) continue;
                var tex = m.mainTexture;
                if (tex != null && !EditorUtility.IsPersistent(tex)) AssetDatabase.CreateAsset(tex, "Assets/Textures/Generated/" + name + "_" + i + ".asset");
                AssetDatabase.CreateAsset(m, "Assets/Materials/Generated/" + name + "_" + (i++) + ".mat");
            }
        }
        int j = 0;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            var me = mf.sharedMesh;
            if (me != null && !EditorUtility.IsPersistent(me)) AssetDatabase.CreateAsset(me, "Assets/Models/Generated/" + name + "_" + (j++) + ".asset");
        }
        PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
    }

    [MenuItem("ClueQuest/Generate Prefabs")]
    public static void GeneratePrefabs()
    {
        ProcBuilder.ClearCaches();
        SavePrefab(ClueFactory.Create(EvidenceManager.GlassId, null, Vector3.zero, 0f), "Clue_BrokenGlass");
        SavePrefab(ClueFactory.Create(EvidenceManager.FootprintId, null, Vector3.zero, 0f), "Clue_Footprint");
        SavePrefab(ClueFactory.Create(EvidenceManager.CardId, null, Vector3.zero, 0f), "Clue_AccessCard");
        SavePrefab(ClueFactory.Marker(null, Vector3.zero, "1", 0f), "EvidenceMarker");

        var dia = new GameObject("Diamond_EternalStar");
        dia.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Diamond();
        dia.AddComponent<MeshRenderer>().sharedMaterial = ProcBuilder.Glass(new Color(0.55f, 0.85f, 1f, 0.75f), 0.98f, null, new Color(0.15f, 0.45f, 0.7f));
        dia.AddComponent<Spin>();
        SavePrefab(dia, "Diamond_EternalStar");

        var bust = new GameObject("InteractiveBoard");
        bust.AddComponent<BoxCollider>().size = new Vector3(1.2f, 1f, 0.1f);
        ExhibitInfo.Add(bust, "Exhibit Board", "Edit this text on the ExhibitInfo component.");
        SavePrefab(bust, "ExhibitInfoBoard");

        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        ProcBuilder.ClearCaches();
        Debug.Log("[ClueQuest] Prefabs generated in Assets/Prefabs");
    }

    // ------------------------------------------------------------------ scenes
    [MenuItem("ClueQuest/Rebuild Scene Files (repair)")]
    public static void RebuildScenes()
    {
        MakeScene(ScenePaths[0], typeof(MainMenuScene));
        MakeScene(ScenePaths[1], typeof(MuseumScene));
        MakeScene(ScenePaths[2], typeof(OfficeScene));
        RegisterScenes();
        Debug.Log("[ClueQuest] Scene files rebuilt.");
    }

    static void MakeScene(string path, System.Type t)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("SceneBootstrap");
        go.AddComponent(t);
        EditorSceneManager.SaveScene(scene, path);
    }

    [MenuItem("ClueQuest/Open Main Menu")]
    public static void OpenMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePaths[0]); }

    // ------------------------------------------------------------------ Android / VR
    [MenuItem("ClueQuest/Configure Android VR Player Settings")]
    public static void ConfigureAndroid()
    {
        PlayerSettings.companyName = "ClueQuest";
        PlayerSettings.productName = "ClueQuest VR";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.cluequest.vr");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.startInFullscreen = true;
        QualitySettings.vSyncCount = 0;
        EditorBuildSettings.scenes = EditorBuildSettings.scenes;
        Debug.Log("[ClueQuest] Android player settings applied. Now enable OpenXR in Project Settings > XR Plug-in Management (Android tab) - see README.");
    }

    [MenuItem("ClueQuest/Build Android APK")]
    public static void BuildAndroid()
    {
        ConfigureAndroid(); RegisterScenes();
        var opts = new BuildPlayerOptions
        {
            scenes = ScenePaths,
            locationPathName = "Builds/ClueQuestVR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        Directory.CreateDirectory("Builds");
        BuildPipeline.BuildPlayer(opts);
    }
}
