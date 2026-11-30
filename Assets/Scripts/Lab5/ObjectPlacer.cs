using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ЛР5: кнопка "Розмістити".
/// Вішається на XR Origin. Створює вибрану страву в позиції та з обертанням
/// індикатора розміщення. Кнопка неактивна (interactable = false), поки площину
/// не знайдено або страву не вибрано; підпис на кнопці пояснює, чого не вистачає.
/// </summary>
public class ObjectPlacer : MonoBehaviour
{
    public PlacementIndicator placementIndicator;
    public ObjectSelectionManager selectionManager;

    public Button placeButton;
    public TMP_Text placeButtonLabel;

    [Tooltip("Скрипт з ЛР2-4: розміщений об'єкт стає 'поточним' для жестів і слідування")]
    public PlaceOrMoveObject placer;

    private void Awake()
    {
        if (placementIndicator == null) placementIndicator = GetComponent<PlacementIndicator>();
        if (placer == null) placer = GetComponent<PlaceOrMoveObject>();
    }

    private void Update()
    {
        bool hasPlane = placementIndicator.HasValidPose;
        bool hasObject = selectionManager.SelectedPrefab != null;

        // Кнопка працює лише коли є і площина, і вибрана страва
        placeButton.interactable = hasPlane && hasObject;

        if (placeButtonLabel != null)
        {
            if (!hasObject) placeButtonLabel.text = "Оберіть страву";
            else if (!hasPlane) placeButtonLabel.text = "Шукаю площину...";
            else placeButtonLabel.text = "Розмістити";
        }
    }

    // On Click() кнопки "Розмістити"
    public void Place()
    {
        GameObject prefab = selectionManager.SelectedPrefab;
        if (prefab == null || !placementIndicator.HasValidPose)
            return;

        // Позиція й обертання - з індикатора розміщення
        Pose pose = placementIndicator.PlacementPose;
        GameObject placed = Instantiate(prefab, pose.position, pose.rotation);

        // Новий об'єкт стає поточним для жестів (ЛР3) і слідування (ЛР4)
        if (placer != null)
            placer.RegisterPlaced(placed);
    }
}
