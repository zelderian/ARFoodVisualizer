using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// ЛР5: індикатор розміщення (кільце на площині).
/// Вішається на XR Origin (поруч з ARRaycastManager).
/// Кожен кадр пускає промінь з ЦЕНТРУ екрана. Якщо промінь влучив у площину -
/// індикатор вмикається і стає в точку влучання; якщо ні - вимикається.
/// Так користувач бачить, куди саме з'явиться об'єкт після натискання "Розмістити".
/// </summary>
public class PlacementIndicator : MonoBehaviour
{
    public ARRaycastManager raycastManager;

    [Tooltip("Об'єкт-індикатор на сцені (екземпляр префаба PlacementReticle)")]
    public GameObject indicator;

    [Tooltip("Поки цей екран відкритий (вибір страви) - індикатор не показується")]
    public GameObject blockingScreen;

    /// <summary>Чи знайдено зараз площину під центром екрана.</summary>
    public bool HasValidPose { get; private set; }

    /// <summary>Позиція й обертання точки на площині під центром екрана.</summary>
    public Pose PlacementPose { get; private set; }

    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private void Awake()
    {
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        if (indicator != null) indicator.SetActive(false);
    }

    private void Update()
    {
        // Центр екрана
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);

        // Промінь з центру екрана - лише в межах виявлених площин
        bool hit = raycastManager.Raycast(screenCenter, hits, TrackableType.PlaneWithinPolygon);

        // Поки відкрито екран вибору страви - індикатор не потрібен
        if (blockingScreen != null && blockingScreen.activeInHierarchy)
            hit = false;

        HasValidPose = hit;

        if (hit)
        {
            // Позиція й обертання - з першого (найближчого) влучання
            PlacementPose = hits[0].pose;
            indicator.SetActive(true);
            indicator.transform.SetPositionAndRotation(PlacementPose.position, PlacementPose.rotation);
        }
        else
        {
            indicator.SetActive(false);
        }
    }
}
