using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Редакторський скрипт: прибирає "розкид" крапок, коли AR-площини перекриваються.
/// Меню: Lab 2 -> Виправити накладання площин
/// Створює копію префаба площини з матеріалом на шейдері Lab/WorldSpacePlane
/// (візерунок у світових координатах) і призначає її в ARPlaneManager.
/// Оригінальні файли з пакета XR Interaction Toolkit не змінюються.
/// </summary>
public static class PlaneVisualFix
{
    private const string SourcePrefab = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Prefabs/AR Feathered Plane.prefab";
    private const string SourceMaterial = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Materials/FeatheredPlaneMaterial.mat";
    private const string Folder = "Assets/Materials/Planes";
    private const string MaterialPath = Folder + "/WorldSpacePlaneMaterial.mat";
    private const string PrefabPath = "Assets/Prefabs/AR World Plane.prefab";

    [MenuItem("Lab 2/Виправити накладання площин")]
    public static void Fix()
    {
        Shader shader = Shader.Find("Lab/WorldSpacePlane");
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Помилка", "Не знайдено шейдер Lab/WorldSpacePlane", "OK");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Materials", "Planes");

        // --- Матеріал: копія оригінального (текстура, кольори, тайлінг) на новому шейдері
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial);
            material = new Material(source) { name = "WorldSpacePlaneMaterial" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.shader = shader;
        EditorUtility.SetDirty(material);

        // --- Префаб площини: копія оригінального з новим матеріалом
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            AssetDatabase.CopyAsset(SourcePrefab, PrefabPath);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                r.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // --- Призначаємо новий префаб в ARPlaneManager
        var planeManager = Object.FindAnyObjectByType<ARPlaneManager>();
        if (planeManager == null)
        {
            EditorUtility.DisplayDialog("Помилка", "На сцені не знайдено ARPlaneManager", "OK");
            return;
        }
        planeManager.planePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        EditorUtility.SetDirty(planeManager);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("Готово",
            "Plane Prefab = AR World Plane (візерунок у світових координатах).\nСцену збережено.", "OK");
    }
}
