using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// ЛР4: керування режимом слідування за камерою (UI-частина).
/// Вішається на XR Origin. Сама формула слідування - у FollowCamera на об'єкті.
/// Кнопка "Слідувати за камерою"  -> ToggleFollow()
/// Кнопка "Позиція: ..."          -> NextOffset() - змінює offset прямо на телефоні
/// </summary>
public class CameraFollower : MonoBehaviour
{
    [System.Serializable]
    public struct OffsetPreset
    {
        public string name;
        public Vector3 offset;
    }

    [Tooltip("Скрипт розміщення - звідси беремо розміщений об'єкт")]
    public PlaceOrMoveObject placer;

    [Tooltip("Камера AR (для визначення точки на площині при відпусканні)")]
    public Camera arCamera;

    public ARRaycastManager raycastManager;

    [Tooltip("Варіанти зміщення, які перемикає кнопка")]
    public OffsetPreset[] offsetPresets =
    {
        new OffsetPreset { name = "по центру", offset = new Vector3(0f,    -0.05f, 0.5f) },
        new OffsetPreset { name = "праворуч",  offset = new Vector3(0.15f, -0.05f, 0.5f) },
        new OffsetPreset { name = "нижче",     offset = new Vector3(0f,    -0.2f,  0.5f) },
        new OffsetPreset { name = "далі",      offset = new Vector3(0f,    -0.05f, 0.9f) },
    };

    public TMP_Text followButtonLabel;
    public TMP_Text offsetButtonLabel;

    public bool IsFollowing => Target != null && Target.isFollowing;

    private int presetIndex;
    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private FollowCamera Target =>
        placer != null && placer.SpawnedObject != null
            ? placer.SpawnedObject.GetComponent<FollowCamera>()
            : null;

    private void Awake()
    {
        if (placer == null) placer = GetComponent<PlaceOrMoveObject>();
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        if (arCamera == null) arCamera = Camera.main;
    }

    private void Start() => UpdateLabels();

    // On Click() кнопки "Слідувати за камерою"
    public void ToggleFollow()
    {
        if (IsFollowing)
            StopFollowing(dropToPlane: true);
        else
            StartFollowing();
    }

    // On Click() кнопки "Позиція: ..."
    public void NextOffset()
    {
        presetIndex = (presetIndex + 1) % offsetPresets.Length;
        ApplyOffset();
        UpdateLabels();
    }

    public void StartFollowing()
    {
        // Якщо об'єкт ще не розміщено - створюємо його одразу перед камерою
        if (placer.SpawnedObject == null)
        {
            Transform cam = arCamera.transform;
            placer.Spawn(cam.position + cam.forward * 0.5f, Quaternion.identity);
        }

        FollowCamera follow = Target;
        if (follow == null)
            return;

        ApplyOffset();
        follow.isFollowing = true;
        UpdateLabels();
    }

    public void StopFollowing(bool dropToPlane)
    {
        FollowCamera follow = Target;
        if (follow == null)
            return;

        follow.isFollowing = false;

        if (dropToPlane)
        {
            // Опускаємо об'єкт на площину в тій точці екрана, де його видно
            Vector2 screenPoint = arCamera.WorldToScreenPoint(follow.transform.position);
            if (raycastManager.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon))
                follow.transform.position = hits[0].pose.position;
        }

        UpdateLabels();
    }

    private void ApplyOffset()
    {
        FollowCamera follow = Target;
        if (follow != null && offsetPresets.Length > 0)
            follow.offset = offsetPresets[presetIndex].offset;
    }

    private void UpdateLabels()
    {
        if (followButtonLabel != null)
            followButtonLabel.text = IsFollowing ? "Відпустити об'єкт" : "Слідувати за камерою";

        if (offsetButtonLabel != null && offsetPresets.Length > 0)
        {
            OffsetPreset p = offsetPresets[presetIndex];
            offsetButtonLabel.text = $"Offset: {p.name} ({p.offset.x:0.##}; {p.offset.y:0.##}; {p.offset.z:0.##})";
        }
    }
}
