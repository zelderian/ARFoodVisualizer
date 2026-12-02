using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Фінальний AR-проєкт: маркер вибраного об'єкта, межі pinch,
/// структура папок, Player Settings і збірка APK.
/// </summary>
public static class FinalARSetup
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string MarkerMat = "Assets/Materials/Lab5/SelectionMarker.mat";
    const string MarkerPrefab = "Assets/Prefabs/SelectionMarker.prefab";

    [MenuItem("Final AR/1. Підготувати проєкт")]
    public static void Prepare()
    {
        // ---- структура папок: Models (сторонні моделі), UI (прев'ю для екрана вибору)
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        foreach (var pack in new[] { "Free Hyper Casual Street Food Pack", "Pizza" })
            if (AssetDatabase.IsValidFolder("Assets/" + pack))
                AssetDatabase.MoveAsset("Assets/" + pack, "Assets/Models/" + pack);
        if (!AssetDatabase.IsValidFolder("Assets/UI")) AssetDatabase.CreateFolder("Assets", "UI");
        if (AssetDatabase.IsValidFolder("Assets/Textures/Lab5/Previews"))
            AssetDatabase.MoveAsset("Assets/Textures/Lab5/Previews", "Assets/UI/Previews");

        // ---- маркер вибраного об'єкта: жовте кільце з текстурою індикатора розміщення
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MarkerMat);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab5/PlacementReticle.mat"));
            AssetDatabase.CreateAsset(mat, MarkerMat);
        }
        mat.SetColor("_Color", new Color(1f, 0.8f, 0.2f, 1f));
        EditorUtility.SetDirty(mat);

        var root = new GameObject("SelectionMarker");
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());   // не заважає тапам по об'єктах
        quad.name = "Ring";
        quad.transform.SetParent(root.transform, false);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.GetComponent<Renderer>().sharedMaterial = mat;
        quad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, MarkerPrefab);
        Object.DestroyImmediate(root);

        // ---- сцена: маркер у PlaceOrMoveObject, межі pinch 0.2x - 3x
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var placer = Object.FindAnyObjectByType<PlaceOrMoveObject>();
        var so = new SerializedObject(placer);
        so.FindProperty("selectionMarkerPrefab").objectReferenceValue = prefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        var pinch = Object.FindAnyObjectByType<PinchScaleController>();
        pinch.minScale = 0.2f;
        pinch.maxScale = 3f;
        EditorUtility.SetDirty(pinch);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        // ---- Player Settings за вимогами
        PlayerSettings.productName = "AR Food Oshurko";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.chnu.artour.oshurko");
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.development = false;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        AssetDatabase.SaveAssets();
        Debug.Log("Final AR: проєкт підготовлено");
    }

    [MenuItem("Final AR/2. Зібрати APK на робочий стіл")]
    public static void Build()
    {
        string desktop = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = System.IO.Path.Combine(desktop, "ARFood_Oshurko.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Final AR: збірка " + report.summary.result + " -> " + options.locationPathName);
    }
}
