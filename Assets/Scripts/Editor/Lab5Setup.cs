using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Редакторський скрипт: одним кліком налаштовує ЛР5 (можна запускати повторно).
/// Меню: Lab 5 -> Налаштувати сцену
/// 1) Індикатор розміщення: текстура кільця, матеріал, префаб PlacementReticle.
/// 2) Страви для вибору: префаби (піца, бургер, хот-дог, пончик) + прев'ю.
/// 3) Canvas: CameraScreen (кнопки, попап сканування, панель налаштувань) і SelectionScreen.
/// 4) Скрипти: PlacementIndicator, ObjectPlacer (XR Origin), ScanPopup (попап),
///    ObjectSelectionManager (Canvas) і всі On Click().
/// </summary>
public static class Lab5Setup
{
    private const string TexFolder = "Assets/Textures/Lab5";
    private const string PreviewFolder = "Assets/UI/Previews";
    private const string MatFolder = "Assets/Materials/Lab5";
    private const string FoodFolder = "Assets/Prefabs/Food";
    private const string ReticleTexPath = TexFolder + "/Reticle.png";
    private const string ReticleMatPath = MatFolder + "/PlacementReticle.mat";
    private const string ReticlePrefabPath = "Assets/Prefabs/PlacementReticle.prefab";
    private const string PizzaPrefab = "Assets/Prefabs/F_Europe_Pizza_Pepperoni.prefab";
    private const string Pack = "Assets/Models/Free Hyper Casual Street Food Pack/Prefabs/";
    private const string LitMaterialPath = "Assets/Materials/Lab4/streetFood_Lit.mat";

    private static readonly (string name, string source, string file)[] Foods =
    {
        ("Піца",    PizzaPrefab, null),
        ("Бургер",  Pack + "F_Europe_Burger_Hamburger.prefab",      "Burger"),
        ("Хот-дог", Pack + "F_Europe_Hotdog_Hotdog_Classic.prefab", "Hotdog"),
        ("Пончик",  Pack + "F_Europe_Bakery_Donut_Chocolate.prefab", "Donut"),
    };

    [MenuItem("Lab 5/Налаштувати сцену")]
    public static void Setup()
    {
        var log = new List<string>();
        try
        {
            EnsureFolder(TexFolder); EnsureFolder(PreviewFolder);
            EnsureFolder(MatFolder); EnsureFolder(FoodFolder);

            GameObject reticlePrefab = SetupReticle();
            log.Add("Індикатор: " + ReticlePrefabPath);

            var items = SetupFoods();
            log.Add($"Страви: {items.Count} (префаби в {FoodFolder}, прев'ю в {PreviewFolder})");

            log.Add(SetupScene(reticlePrefab, items));
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            log.Add("ПОМИЛКА: " + e.Message);
        }

        AssetDatabase.SaveAssets();
        string msg = string.Join("\n", log);
        Debug.Log("[Lab5Setup]\n" + msg);
        EditorUtility.DisplayDialog("ЛР5", msg, "OK");
    }

    // ------------------------------------------------------------------ 1. Індикатор

    private static GameObject SetupReticle()
    {
        // Текстура кільця з крапкою в центрі
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ring = Band(r, 0.80f, 0.95f, 0.02f);
            float inner = Band(r, 0.55f, 0.60f, 0.015f) * 0.6f;
            float dot = 1f - Smooth(0.07f, 0.10f, r);
            float a = Mathf.Clamp01(Mathf.Max(ring, Mathf.Max(inner, dot)));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        File.WriteAllBytes(ReticleTexPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ReticleTexPath);
        var ti = (TextureImporter)AssetImporter.GetAtPath(ReticleTexPath);
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.SaveAndReimport();
        var reticleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ReticleTexPath);

        // Матеріал
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ReticleMatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Lab/Reticle")) { name = "PlacementReticle" };
            AssetDatabase.CreateAsset(mat, ReticleMatPath);
        }
        mat.shader = Shader.Find("Lab/Reticle");
        mat.SetTexture("_MainTex", reticleTex);
        mat.SetColor("_Color", new Color(1f, 1f, 1f, 0.95f));
        EditorUtility.SetDirty(mat);

        // Префаб: корінь (стоїть на площині) + горизонтальний квад з кільцем
        var root = new GameObject("PlacementReticle");
        var ringGO = new GameObject("Ring", typeof(MeshFilter), typeof(MeshRenderer));
        ringGO.transform.SetParent(root.transform, false);
        ringGO.transform.localPosition = new Vector3(0f, 0.003f, 0f);   // трохи над площиною
        ringGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);  // лежить горизонтально
        ringGO.transform.localScale = Vector3.one * 0.15f;               // діаметр 15 см
        ringGO.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var mr = ringGO.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, ReticlePrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static float Band(float r, float from, float to, float soft)
    {
        return Smooth(from - soft, from, r) * (1f - Smooth(to, to + soft, r));
    }

    // Плавний перехід 0 -> 1, коли x іде від edge0 до edge1 (як smoothstep у шейдерах)
    private static float Smooth(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    // ------------------------------------------------------------------ 2. Страви

    private static List<ObjectSelectionManager.FoodItem> SetupFoods()
    {
        var litMat = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
        var pizza = AssetDatabase.LoadAssetAtPath<GameObject>(PizzaPrefab);
        float targetSize = MeasureSize(pizza) * 1.3f;   // інші страви - приблизно як піца

        var items = new List<ObjectSelectionManager.FoodItem>();
        foreach (var f in Foods)
        {
            GameObject prefab = f.file == null ? pizza : MakeFoodPrefab(f.source, f.file, litMat, targetSize);
            string previewPath = $"{PreviewFolder}/{(f.file ?? "Pizza")}.png";
            Sprite preview = MakePreview(prefab, previewPath);
            items.Add(new ObjectSelectionManager.FoodItem { name = f.name, prefab = prefab, preview = preview });
        }
        return items;
    }

    private static GameObject MakeFoodPrefab(string sourcePath, string file, Material litMat, float targetSize)
    {
        string path = $"{FoodFolder}/{file}.prefab";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = file;
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // Матеріал URP Lit (як у піци з ЛР4) - реагує на освітлення
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = litMat;
            r.sharedMaterials = mats;
        }

        // Масштаб - щоб розмір був близький до піци
        float current = MeasureSize(go);
        if (current > 0.0001f)
            go.transform.localScale *= targetSize / current;

        // Колайдер (для жестів ЛР3), FoodObject (анімація) і FollowCamera (ЛР4)
        Bounds b = LocalBounds(go);
        var box = GetOrAdd<BoxCollider>(go);
        box.center = b.center;
        box.size = new Vector3(b.size.x, Mathf.Max(b.size.y, b.size.x * 0.25f), b.size.z);
        if (go.GetComponent<FoodObject>() == null) go.AddComponent<FoodObject>();
        if (go.GetComponent<FollowCamera>() == null) go.AddComponent<FollowCamera>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static float MeasureSize(GameObject prefabOrInstance)
    {
        GameObject go = prefabOrInstance;
        bool temp = !go.scene.IsValid();
        if (temp) go = (GameObject)PrefabUtility.InstantiatePrefab(prefabOrInstance);
        Bounds b = WorldBounds(go);
        if (temp) Object.DestroyImmediate(go);
        return Mathf.Max(b.size.x, b.size.y, b.size.z);
    }

    private static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    private static Bounds LocalBounds(GameObject root)
    {
        Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
        bool has = false; Bounds bounds = default;
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Matrix4x4 m = toRoot * mf.transform.localToWorldMatrix;
            Bounds mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(corner);
                if (!has) { bounds = new Bounds(p, Vector3.zero); has = true; } else bounds.Encapsulate(p);
            }
        }
        return bounds;
    }

    // Прев'ю: рендер 3D-моделі в PNG через PreviewRenderUtility
    private static Sprite MakePreview(GameObject prefab, string path)
    {
        Texture2D tex = null;
        var pru = new PreviewRenderUtility();
        try
        {
            var cam = pru.camera;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.93f, 0.93f, 1f);
            cam.fieldOfView = 30f;

            GameObject go = pru.InstantiatePrefabInScene(prefab);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Bounds b = WorldBounds(go);
            float radius = Mathf.Max(b.extents.magnitude, 0.001f);
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            Vector3 dir = Quaternion.Euler(35f, -30f, 0f) * Vector3.forward;
            cam.transform.position = b.center - dir * dist;
            cam.transform.rotation = Quaternion.LookRotation(dir);
            cam.nearClipPlane = dist * 0.05f;
            cam.farClipPlane = dist * 5f;

            pru.lights[0].intensity = 1.3f;
            pru.lights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            pru.lights[1].intensity = 0.7f;
            pru.ambientColor = new Color(0.45f, 0.45f, 0.45f);

            pru.BeginStaticPreview(new Rect(0, 0, 512, 512));
            pru.Render(true);
            tex = pru.EndStaticPreview();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Lab5Setup] PreviewRenderUtility: " + e.Message);
        }
        finally
        {
            pru.Cleanup();
        }

        if (tex == null)
        {
            // Запасний варіант - стандартне прев'ю Unity
            for (int i = 0; i < 200 && tex == null; i++)
            {
                tex = AssetPreview.GetAssetPreview(prefab);
                if (tex == null) System.Threading.Thread.Sleep(50);
            }
        }

        if (tex != null)
            File.WriteAllBytes(path, tex.EncodeToPNG());

        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------------ 3-4. Сцена

    private static string SetupScene(GameObject reticlePrefab, List<ObjectSelectionManager.FoodItem> items)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var raycastManager = Object.FindAnyObjectByType<ARRaycastManager>();
        var planeManager = Object.FindAnyObjectByType<ARPlaneManager>();
        GameObject template = FindInScene("ToggleButton");
        GameObject stateText = FindInScene("StateText");
        if (raycastManager == null || planeManager == null || template == null || stateText == null)
            return "ПОМИЛКА: не знайдено XR Origin / ARPlaneManager / ToggleButton / StateText";

        GameObject origin = raycastManager.gameObject;
        Transform canvas = FindCanvasRoot(template.transform);
        TMP_FontAsset font = stateText.GetComponent<TMP_Text>().font;

        // --- Canvas: Overlay + Scale With Screen Size 1080x1920
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

        // ================= CameraScreen
        RectTransform cameraScreen = Child(canvas, "CameraScreen");
        Stretch(cameraScreen);

        // Стан сесії (ЛР2) - зверху зліва
        stateText.transform.SetParent(cameraScreen, false);
        var stateRect = (RectTransform)stateText.transform;
        stateRect.sizeDelta = new Vector2(660, stateRect.sizeDelta.y);

        // Панель налаштувань (кнопки ЛР2 і ЛР4, значення освітлення)
        RectTransform settings = Child(cameraScreen, "SettingsPanel");
        Stretch(settings);
        MoveInto(settings, "LightInfoText");
        MoveInto(settings, "LightColorSwatch");
        PlaceBottomCenter(MoveInto(settings, "ToggleButton"), 380);
        PlaceBottomCenter(MoveInto(settings, "FollowButton"), 520);
        PlaceBottomCenter(MoveInto(settings, "OffsetButton"), 660);
        PlaceBottomCenter(MoveInto(settings, "LightModeButton"), 800);
        settings.gameObject.SetActive(false);

        // Кнопка "Налаштування" - зверху справа
        var settingsButton = MakeButton(template, cameraScreen, "SettingsButton", "Налаштування",
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(340, 110), Color.white);

        // Напис "Вибрано: ..." над кнопками
        var selectedLabel = MakeText(cameraScreen, "SelectedLabel", "Страву не вибрано", font, 48,
            TextAlignmentOptions.Center, Color.white);
        SetRect(selectedLabel.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0),
            new Vector2(0, 250), new Vector2(1000, 90));

        // Кнопки внизу: "Вибрати страву" (зліва) і "Розмістити" (справа)
        var chooseButton = MakeButton(template, cameraScreen, "ChooseObjectButton", "Вибрати страву",
            new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 60), new Vector2(480, 160), new Color(1f, 0.86f, 0.45f));
        var placeButton = MakeButton(template, cameraScreen, "PlaceButton", "Розмістити",
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 60), new Vector2(480, 160), new Color(0.45f, 0.85f, 0.5f));

        // Попап "Проскануйте простір..." - по центру
        RectTransform popup = Child(cameraScreen, "ScanPopup");
        SetRect(popup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0, 120), new Vector2(920, 380));
        var popupImage = GetOrAdd<Image>(popup.gameObject);
        popupImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        popupImage.type = Image.Type.Sliced;
        popupImage.color = new Color(0f, 0f, 0f, 0.72f);
        popupImage.raycastTarget = false;
        GetOrAdd<CanvasGroup>(popup.gameObject);
        var popupTitle = MakeText(popup, "Title", "Проскануйте простір", font, 60, TextAlignmentOptions.Center, Color.white);
        popupTitle.fontStyle = FontStyles.Bold;
        SetRect(popupTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
            new Vector2(0, -40), new Vector2(-60, 90));
        var popupBody = MakeText(popup, "Message",
            "Повільно поводьте телефоном над підлогою або столом, поки не з'явиться сітка площини",
            font, 40, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.9f));
        SetRect(popupBody.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
            new Vector2(0, -40), new Vector2(-80, -170));
        var scanPopup = GetOrAdd<ScanPopup>(popup.gameObject);
        scanPopup.planeManager = planeManager;

        // ================= SelectionScreen
        RectTransform selection = Child(canvas, "SelectionScreen");
        Stretch(selection);
        var selBg = GetOrAdd<Image>(selection.gameObject);
        selBg.color = new Color(0.08f, 0.08f, 0.1f, 0.96f);
        selBg.raycastTarget = true;   // блокує натискання "крізь" екран

        var title = MakeText(selection, "Title", "Оберіть страву", font, 72, TextAlignmentOptions.Center, Color.white);
        title.fontStyle = FontStyles.Bold;
        SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
            new Vector2(0, -140), new Vector2(0, 140));

        RectTransform grid = Child(selection, "Cards");
        SetRect(grid, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        grid.offsetMin = new Vector2(60, 320);
        grid.offsetMax = new Vector2(-60, -320);
        var layout = GetOrAdd<GridLayoutGroup>(grid.gameObject);
        layout.cellSize = new Vector2(440, 520);
        layout.spacing = new Vector2(40, 40);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 2;

        var backButton = MakeButton(template, selection, "BackButton", "Назад",
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(500, 140), Color.white);

        // Менеджер вибору - на Canvas
        var manager = GetOrAdd<ObjectSelectionManager>(canvas.gameObject);
        manager.cameraScreen = cameraScreen.gameObject;
        manager.selectionScreen = selection.gameObject;
        manager.settingsPanel = settings.gameObject;
        manager.selectedLabel = selectedLabel;
        manager.items = items.ToArray();

        // Картки страв
        var cardImages = new Image[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            RectTransform card = Child(grid, $"Card_{i}");
            var bg = GetOrAdd<Image>(card.gameObject);
            bg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            var button = GetOrAdd<Button>(card.gameObject);
            button.targetGraphic = bg;
            ClearOnClick(button);
            UnityEventTools.AddIntPersistentListener(button.onClick, manager.SelectItem, i);
            EditorUtility.SetDirty(button);

            RectTransform previewRect = Child(card, "Preview");
            SetRect(previewRect, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.96f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            previewRect.offsetMin = previewRect.offsetMax = Vector2.zero;
            var previewImg = GetOrAdd<Image>(previewRect.gameObject);
            previewImg.sprite = items[i].preview;
            previewImg.preserveAspect = true;
            previewImg.raycastTarget = false;

            var name = MakeText(card, "Name", items[i].name, font, 50, TextAlignmentOptions.Center, new Color(0.1f, 0.1f, 0.1f));
            SetRect(name.rectTransform, new Vector2(0, 0), new Vector2(1, 0.24f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;

            cardImages[i] = bg;
        }
        manager.cardBackgrounds = cardImages;
        selection.gameObject.SetActive(false);

        // ================= Індикатор розміщення на сцені
        GameObject reticle = null;
        foreach (var rootGO in scene.GetRootGameObjects())
            if (rootGO.name == "PlacementReticle") reticle = rootGO;
        if (reticle == null)
        {
            reticle = (GameObject)PrefabUtility.InstantiatePrefab(reticlePrefab, scene);
            reticle.name = "PlacementReticle";
        }
        reticle.SetActive(false);

        var indicator = GetOrAdd<PlacementIndicator>(origin);
        indicator.raycastManager = raycastManager;
        indicator.indicator = reticle;
        indicator.blockingScreen = selection.gameObject;

        // ================= Кнопка "Розмістити"
        var placer = GetOrAdd<ObjectPlacer>(origin);
        placer.placementIndicator = indicator;
        placer.selectionManager = manager;
        placer.placeButton = placeButton;
        placer.placeButtonLabel = placeButton.GetComponentInChildren<TMP_Text>();
        placer.placer = origin.GetComponent<PlaceOrMoveObject>();

        // ЛР5: розміщення - кнопкою, тап по площині більше не ставить піцу
        if (placer.placer != null)
        {
            var so = new SerializedObject(placer.placer);
            so.FindProperty("tapToPlace").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================= On Click()
        SetOnClick(chooseButton, manager.OpenSelection);
        SetOnClick(backButton, manager.CloseSelection);
        SetOnClick(placeButton, placer.Place);
        SetOnClick(settingsButton, manager.ToggleSettings);

        foreach (var o in new Object[] { manager, indicator, placer, scanPopup, scaler, c })
            EditorUtility.SetDirty(o);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Canvas: CameraScreen (кнопки, попап, налаштування) + SelectionScreen (картки).\n" +
               "XR Origin: PlacementIndicator, ObjectPlacer. Сцену збережено.";
    }

    // ------------------------------------------------------------------ helpers

    private static Transform FindCanvasRoot(Transform t)
    {
        Transform result = null;
        for (var p = t; p != null; p = p.parent)
            if (p.GetComponent<Canvas>() != null) result = p;
        return result;
    }

    private static RectTransform Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            t = go.transform;
        }
        return (RectTransform)t;
    }

    private static RectTransform MoveInto(Transform parent, string name)
    {
        GameObject go = FindInScene(name);
        if (go == null) return null;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static GameObject FindInScene(string name)
    {
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            if (t.name == name && t.gameObject.scene.IsValid())
                return t.gameObject;
        return null;
    }

    private static void PlaceBottomCenter(RectTransform rt, float y)
    {
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.anchoredPosition = new Vector2(0, y);
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string text, TMP_FontAsset font,
        float size, TextAlignmentOptions align, Color color)
    {
        RectTransform rt = Child(parent, name);
        var tmp = GetOrAdd<TextMeshProUGUI>(rt.gameObject);
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button MakeButton(GameObject template, Transform parent, string name, string label,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
    {
        Transform t = parent.Find(name);
        GameObject go = t != null ? t.gameObject : Object.Instantiate(template, parent);
        go.name = name;
        go.SetActive(true);
        var rt = (RectTransform)go.transform;
        SetRect(rt, anchor, anchor, pivot, pos, size);
        go.GetComponentInChildren<TMP_Text>().text = label;
        var img = go.GetComponent<Image>();
        if (img != null) img.color = color;
        var button = go.GetComponent<Button>();
        ClearOnClick(button);
        return button;
    }

    private static void ClearOnClick(Button button)
    {
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
    }

    private static void SetOnClick(Button button, UnityEngine.Events.UnityAction action)
    {
        ClearOnClick(button);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        return go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
