using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Вішається на XR Origin (поруч з ARRaycastManager).
/// ЛР2: перший тап по площині -> Instantiate об'єкта,
///      наступні тапи по площині -> переміщення вже створеного об'єкта.
/// ЛР3: щоб не конфліктувати з жестами, розміщення спрацьовує лише на
///      КОРОТКИЙ тап ОДНИМ пальцем по площині, НЕ по самому об'єкту
///      (тапи по об'єкту - це подвійний/потрійний тап, перетягування).
/// </summary>
[RequireComponent(typeof(ARRaycastManager))]
public class PlaceOrMoveObject : MonoBehaviour
{
    [Tooltip("Префаб моделі з Asset Store")]
    [SerializeField] private GameObject objectPrefab;

    [Tooltip("Камера AR (для перевірки, чи тап припав на об'єкт)")]
    [SerializeField] private Camera arCamera;

    [Tooltip("Максимальна тривалість тапу, сек")]
    [SerializeField] private float maxTapDuration = 0.3f;

    [Tooltip("Максимальне зміщення пальця за тап, пікселів")]
    [SerializeField] private float maxTapMovement = 30f;

    [Tooltip("ЛР2: ставити/переносити об'єкт тапом по площині. У ЛР5 вимкнено - розміщення кнопкою \"Розмістити\"")]
    [SerializeField] private bool tapToPlace = true;

    /// <summary>Розміщений об'єкт (потрібен скриптам масштабування й обертання).</summary>
    [Tooltip("Маркер-кільце під вибраним об'єктом")]
    [SerializeField] private GameObject selectionMarkerPrefab;

    /// <summary>Вибраний об'єкт: на нього діють жести і слідування за камерою.</summary>
    public GameObject SpawnedObject => spawnedObject;

    private Transform selectionMarker;

    private ARRaycastManager raycastManager;
    private CameraFollower follower;   
    private GameObject spawnedObject;

    private float touchStartTime;
    private Vector2 touchStartPosition;
    private int maxFingers;

    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void OnEnable()  => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    private void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        follower = GetComponent<CameraFollower>();
        if (arCamera == null) arCamera = Camera.main;
    }

    private void Update()
    {
        int count = Touch.activeTouches.Count;

        if (count > 0)
        {
            maxFingers = Mathf.Max(maxFingers, count);
            Touch touch = Touch.activeTouches[0];

            if (count == 1 && touch.phase == TouchPhase.Began)
            {
                touchStartTime = Time.time;
                touchStartPosition = touch.screenPosition;
                maxFingers = 1;
            }

            if (count == 1 && touch.phase == TouchPhase.Ended)
            {
                bool isTap = maxFingers == 1
                             && Time.time - touchStartTime <= maxTapDuration
                             && (touch.screenPosition - touchStartPosition).magnitude <= maxTapMovement;
                if (isTap)
                    TryPlace(touch.screenPosition);
            }
            return;
        }

#if UNITY_EDITOR
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            TryPlace(Mouse.current.position.ReadValue());
#endif
    }

    private void TryPlace(Vector2 screenPosition)
    {
        if (!tapToPlace)
            return;

        if (IsOverUI(screenPosition))
            return;

        if (FoodObject.FindAtScreenPoint(arCamera, screenPosition) != null)
            return;

        if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            if (follower != null && follower.IsFollowing)
                follower.StopFollowing(dropToPlane: false);

            if (spawnedObject == null)
            {
                // Перше натискання - створюємо об'єкт
                Spawn(hitPose.position, hitPose.rotation);
            }
            else
            {
                // Повторне натискання - переміщуємо існуючий об'єкт
                spawnedObject.transform.position = hitPose.position;
            }
        }
    }

    /// <summary>
    /// Створює об'єкт у заданій точці (якщо його ще немає) і повертає його.
    /// Використовується і тапом по площині, і кнопкою "Слідувати за камерою".
    /// </summary>
    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        if (spawnedObject == null)
        {
            RegisterPlaced(Instantiate(objectPrefab, position, rotation));
        }
        return spawnedObject;
    }

    /// <summary>
    /// ЛР5: об'єкт, розміщений кнопкою "Розмістити", стає поточним -
    /// з ним працюють жести (ЛР3) і слідування за камерою (ЛР4).
    /// </summary>
    public void RegisterPlaced(GameObject obj)
    {
        if (follower != null && follower.IsFollowing)
            follower.StopFollowing(dropToPlane: false);

        EnsureInteractable(obj);
        Select(obj);

        FollowCamera follow = obj.GetComponent<FollowCamera>();
        if (follow == null)
            follow = obj.AddComponent<FollowCamera>();
        if (arCamera != null)
            follow.arCamera = arCamera.transform;
    }

    /// <summary>
    /// Страховка: якщо на префабі немає колайдера або FoodObject - додаємо їх,
    /// інакше Physics.Raycast не знайде об'єкт.
    /// </summary>
    private static void EnsureInteractable(GameObject obj)
    {
        if (obj.GetComponent<Collider>() == null)
        {
            var box = obj.AddComponent<BoxCollider>();
            Bounds bounds = new Bounds(obj.transform.position, Vector3.zero);
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                bounds.Encapsulate(r.bounds);
            box.center = obj.transform.InverseTransformPoint(bounds.center);
            Vector3 s = obj.transform.lossyScale;
            box.size = new Vector3(bounds.size.x / s.x, bounds.size.y / s.y, bounds.size.z / s.z);
        }

        if (obj.GetComponent<FoodObject>() == null)
            obj.AddComponent<FoodObject>();
    }

    /// <summary>
    /// Вибір об'єкта тапом. Попередній об'єкт перестає слідувати за камерою,
    /// маркер-кільце переходить під новий об'єкт.
    /// </summary>
    public void Select(GameObject obj)
    {
        if (obj == spawnedObject)
            return;

        if (follower != null && follower.IsFollowing)
            follower.StopFollowing(dropToPlane: false);

        spawnedObject = obj;

        if (selectionMarker == null && selectionMarkerPrefab != null)
            selectionMarker = Instantiate(selectionMarkerPrefab).transform;
    }

    private void LateUpdate()
    {
        if (selectionMarker == null)
            return;

        selectionMarker.gameObject.SetActive(spawnedObject != null);
        if (spawnedObject == null)
            return;

        // Кільце під об'єктом, розміром трохи більше за його основу
        Bounds b = new Bounds(spawnedObject.transform.position, Vector3.zero);
        foreach (var r in spawnedObject.GetComponentsInChildren<Renderer>())
            b.Encapsulate(r.bounds);
        selectionMarker.position = new Vector3(b.center.x, b.min.y + 0.002f, b.center.z);
        float size = Mathf.Max(b.size.x, b.size.z) * 1.4f;
        selectionMarker.localScale = new Vector3(size, size, size);
    }

    /// <summary>Чи торкнувся палець кнопки або іншого елемента UI (тоді жести не обробляємо).</summary>
    public static bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        var data = new PointerEventData(EventSystem.current) { position = screenPosition };
        uiHits.Clear();
        EventSystem.current.RaycastAll(data, uiHits);
        return uiHits.Count > 0;
    }
}
