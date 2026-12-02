using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Редакторський скрипт: одним кліком налаштовує ЛР4 (можна запускати повторно).
/// Меню: Lab 4 -> Налаштувати сцену і префаб
/// 1) Префаб піци: матеріал URP Lit (Unlit не реагує на світло) + скрипт FollowCamera.
/// 2) ARCameraManager: увімкнено оцінку освітлення (Ambient Intensity + Ambient Color).
/// 3) Directional Light: LightEstimationController з полями ARCameraManager, Light, UI.
/// 4) XR Origin: CameraFollower (кнопки слідування та зміни offset).
/// 5) Canvas: текст зі значеннями освітлення, квадрат кольору світла, три кнопки.
/// </summary>
public static class Lab4Setup
{
    private const string PrefabPath = "Assets/Prefabs/F_Europe_Pizza_Pepperoni.prefab";
    private const string MaterialFolder = "Assets/Materials/Lab4";
    private const string MaterialPath = MaterialFolder + "/streetFood_Lit.mat";
    private const string TexturePath = "Assets/Models/Free Hyper Casual Street Food Pack/Textures/streetFood_BC.png";

    [MenuItem("Lab 4/Налаштувати сцену і префаб")]
    public static void Setup()
    {
        string log = SetupPrefab() + "\n" + SetupScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[Lab4Setup]\n" + log);
        EditorUtility.DisplayDialog("ЛР4 налаштовано", log, "OK");
    }

    private static string SetupPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Materials", "Lab4");

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
                return "ПОМИЛКА: не знайдено шейдер Universal Render Pipeline/Lit";
            material = new Material(lit) { name = "streetFood_Lit" };
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        material.SetTexture("_BaseMap", texture);
        material.mainTexture = texture;
        material.SetFloat("_Smoothness", 0.2f);
        material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            int count = 0;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                r.sharedMaterials = mats;
                count++;
            }

            if (!root.TryGetComponent(out FollowCamera follow))
                follow = root.AddComponent<FollowCamera>();
            follow.offset = new Vector3(0f, -0.05f, 0.5f);
            follow.isFollowing = false;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            return $"Префаб: матеріал streetFood_Lit (URP Lit) на {count} мешах + FollowCamera.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static string SetupScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var raycastManager = Object.FindAnyObjectByType<ARRaycastManager>();
        var cameraManager = Object.FindAnyObjectByType<ARCameraManager>();
        GameObject lightGO = GameObject.Find("Directional Light");
        GameObject stateText = GameObject.Find("StateText");
        GameObject toggleButton = GameObject.Find("ToggleButton");

        if (raycastManager == null || cameraManager == null || lightGO == null || stateText == null || toggleButton == null)
            return "ПОМИЛКА: не знайдено XR Origin / ARCameraManager / Directional Light / StateText / ToggleButton.";

        GameObject origin = raycastManager.gameObject;
        var placer = origin.GetComponent<PlaceOrMoveObject>();
        Transform canvas = toggleButton.transform.parent;

        // --- 1. Оцінка освітлення на ARCameraManager (Ambient Intensity + Ambient Color)
        cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;
        EditorUtility.SetDirty(cameraManager);

        // --- 2. Текст зі значеннями освітлення (копія StateText без скрипта стану)
        GameObject info = FindChild(canvas, "LightInfoText");
        if (info == null)
        {
            info = Object.Instantiate(stateText, canvas);
            info.name = "LightInfoText";
            foreach (var d in info.GetComponents<ARSessionStateDisplay>())
                Object.DestroyImmediate(d);
        }
        var infoRect = (RectTransform)info.transform;
        var stateRect = (RectTransform)stateText.transform;
        infoRect.anchorMin = infoRect.anchorMax = new Vector2(0, 1);
        infoRect.pivot = new Vector2(0, 1);
        infoRect.anchoredPosition = stateRect.anchoredPosition + new Vector2(0, -stateRect.sizeDelta.y - 10);
        infoRect.sizeDelta = new Vector2(stateRect.sizeDelta.x - 160, 520);
        var infoTmp = info.GetComponent<TMP_Text>();
        infoTmp.text = "Освітлення: очікування даних...";
        infoTmp.fontSize = Mathf.Min(stateText.GetComponent<TMP_Text>().fontSize * 0.75f, 34f);
        infoTmp.raycastTarget = false;

        // --- 3. Квадрат з кольором світла (праворуч від тексту)
        GameObject swatchGO = FindChild(canvas, "LightColorSwatch");
        if (swatchGO == null)
        {
            swatchGO = new GameObject("LightColorSwatch", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            swatchGO.transform.SetParent(canvas, false);
        }
        var swatchRect = (RectTransform)swatchGO.transform;
        swatchRect.anchorMin = swatchRect.anchorMax = new Vector2(1, 1);
        swatchRect.pivot = new Vector2(1, 1);
        swatchRect.anchoredPosition = new Vector2(-20, infoRect.anchoredPosition.y);
        swatchRect.sizeDelta = new Vector2(120, 120);
        var swatch = swatchGO.GetComponent<Image>();
        swatch.color = Color.white;
        swatch.raycastTarget = false;

        // --- 4. Контролер освітлення на Directional Light
        var lightController = GetOrAdd<LightEstimationController>(lightGO);
        lightController.arCameraManager = cameraManager;
        lightController.mainLight = lightGO.GetComponent<Light>();
        lightController.infoText = infoTmp;
        lightController.colorSwatch = swatch;

        // --- 5. Керування слідуванням на XR Origin
        var follower = GetOrAdd<CameraFollower>(origin);
        follower.placer = placer;
        follower.arCamera = cameraManager.GetComponent<Camera>();
        follower.raycastManager = raycastManager;

        // --- 6. Кнопки (копії кнопки площин, одна над одною)
        var followButton = CreateButton(toggleButton, canvas, "FollowButton", 140, "Слідувати за камерою");
        SetOnClick(followButton.GetComponent<Button>(), follower.ToggleFollow);
        follower.followButtonLabel = followButton.GetComponentInChildren<TMP_Text>();

        var offsetButton = CreateButton(toggleButton, canvas, "OffsetButton", 280, "Offset: по центру");
        SetOnClick(offsetButton.GetComponent<Button>(), follower.NextOffset);
        follower.offsetButtonLabel = offsetButton.GetComponentInChildren<TMP_Text>();
        ((RectTransform)offsetButton.transform).sizeDelta = new Vector2(700, 120);

        var lightButton = CreateButton(toggleButton, canvas, "LightModeButton", 420, "Світло: Ambient");
        SetOnClick(lightButton.GetComponent<Button>(), lightController.ToggleMode);
        lightController.modeButtonLabel = lightButton.GetComponentInChildren<TMP_Text>();

        foreach (var o in new Object[] { lightController, follower, infoTmp, swatch })
            EditorUtility.SetDirty(o);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        return "ARCameraManager: Light Estimation = Ambient Intensity + Ambient Color.\n" +
               "Directional Light: LightEstimationController (ARCameraManager, Light, UI).\n" +
               "XR Origin: CameraFollower.\n" +
               "Canvas: LightInfoText, LightColorSwatch, FollowButton, OffsetButton, LightModeButton.\n" +
               "Сцену збережено.";
    }

    private static GameObject CreateButton(GameObject template, Transform canvas, string name, float extraY, string label)
    {
        GameObject go = FindChild(canvas, name);
        if (go == null)
        {
            go = Object.Instantiate(template, canvas);
            go.name = name;
        }
        var rt = (RectTransform)go.transform;
        var templateRt = (RectTransform)template.transform;
        rt.anchorMin = templateRt.anchorMin;
        rt.anchorMax = templateRt.anchorMax;
        rt.pivot = templateRt.pivot;
        rt.sizeDelta = templateRt.sizeDelta;
        rt.anchoredPosition = templateRt.anchoredPosition + new Vector2(0, extraY);
        go.GetComponentInChildren<TMP_Text>().text = label;
        return go;
    }

    private static void SetOnClick(Button button, UnityEngine.Events.UnityAction action)
    {
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static GameObject FindChild(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        return t != null ? t.gameObject : null;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        return go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
    }
}
