using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// ЛР5: попап "Проскануйте простір...".
/// Вішається на сам попап (панель з CanvasGroup).
/// Стан сканування береться з ARPlaneManager: підписка на подію trackablesChanged
/// (площини додано / оновлено / видалено) і підрахунок площин, які зараз
/// відстежуються (trackingState == Tracking).
///   0 площин  -> попап показується (одразу після запуску);
///   є площина -> попап плавно зникає;
///   площини втрачено -> через reappearDelay секунд попап з'являється знову.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class ScanPopup : MonoBehaviour
{
    public ARPlaneManager planeManager;

    [Tooltip("Швидкість появи / зникнення (анімація прозорості)")]
    public float fadeSpeed = 4f;

    [Tooltip("Через скільки секунд без площин попап з'являється знову")]
    public float reappearDelay = 1.5f;

    private CanvasGroup canvasGroup;
    private int trackedPlanes;
    private float timeWithoutPlanes;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (planeManager == null) planeManager = FindAnyObjectByType<ARPlaneManager>();

        // Попап не заважає натискати кнопки під ним
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        canvasGroup.alpha = 1f;   // одразу після запуску попап видно
    }

    private void OnEnable()
    {
        if (planeManager != null)
            planeManager.trackablesChanged.AddListener(OnPlanesChanged);
        CountPlanes();
    }

    private void OnDisable()
    {
        if (planeManager != null)
            planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
    }

    // Подія ARPlaneManager: площини додано, оновлено або видалено
    private void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
    {
        CountPlanes();
    }

    private void CountPlanes()
    {
        trackedPlanes = 0;
        if (planeManager == null)
            return;

        foreach (ARPlane plane in planeManager.trackables)
        {
            if (plane.trackingState == TrackingState.Tracking)
                trackedPlanes++;
        }
    }

    private void Update()
    {
        bool hasPlanes = trackedPlanes > 0;

        if (hasPlanes)
            timeWithoutPlanes = 0f;
        else
            timeWithoutPlanes += Time.deltaTime;

        // Показуємо, якщо площин немає (на старті - одразу, після втрати - із затримкою)
        bool show = !hasPlanes && (timeWithoutPlanes >= reappearDelay || canvasGroup.alpha > 0.5f);

        // Плавна анімація прозорості
        float target = show ? 1f : 0f;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, fadeSpeed * Time.deltaTime);
    }
}
