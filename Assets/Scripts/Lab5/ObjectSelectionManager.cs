using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ЛР5: екран вибору страви.
/// Вішається на Canvas. Перемикає два екрани через SetActive():
///   CameraScreen    - екран з камерою (кнопки "Вибрати страву" і "Розмістити");
///   SelectionScreen - екран з картками страв.
/// Вибраний префаб зберігається в полі цього менеджера (SelectedPrefab),
/// звідти його бере скрипт розміщення ObjectPlacer.
/// </summary>
public class ObjectSelectionManager : MonoBehaviour
{
    [System.Serializable]
    public class FoodItem
    {
        public string name;        // назва для UI
        public GameObject prefab;  // що розміщувати
        public Sprite preview;     // прев'ю на картці
    }

    [Header("Екрани")]
    public GameObject cameraScreen;
    public GameObject selectionScreen;

    [Tooltip("Панель з кнопками попередніх лабораторних (площини, слідування, світло)")]
    public GameObject settingsPanel;

    [Header("Страви")]
    public FoodItem[] items;

    [Tooltip("Фони карток - щоб підсвітити вибрану")]
    public Image[] cardBackgrounds;

    [Tooltip("Напис на екрані камери: що зараз вибрано")]
    public TMP_Text selectedLabel;

    public Color normalCardColor = Color.white;
    public Color selectedCardColor = new Color(1f, 0.8f, 0.3f);

    /// <summary>Індекс вибраної страви (-1 - нічого не вибрано).</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Вибраний префаб або null.</summary>
    public GameObject SelectedPrefab =>
        SelectedIndex >= 0 && SelectedIndex < items.Length ? items[SelectedIndex].prefab : null;

    private void Start()
    {
        // На старті - екран камери
        CloseSelection();
        UpdateUI();
    }

    // On Click() кнопки "Вибрати страву"
    public void OpenSelection()
    {
        cameraScreen.SetActive(false);
        selectionScreen.SetActive(true);
    }

    // On Click() кнопки "Назад"
    public void CloseSelection()
    {
        selectionScreen.SetActive(false);
        cameraScreen.SetActive(true);
    }

    // On Click() кнопки "Налаштування"
    public void ToggleSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(!settingsPanel.activeSelf);
    }

    // On Click() картки страви (індекс задано в інспекторі)
    public void SelectItem(int index)
    {
        SelectedIndex = index;
        UpdateUI();
        CloseSelection();   // після вибору - одразу назад до камери
    }

    private void UpdateUI()
    {
        if (selectedLabel != null)
            selectedLabel.text = SelectedIndex >= 0
                ? $"Вибрано: {items[SelectedIndex].name}"
                : "Страву не вибрано";

        if (cardBackgrounds != null)
        {
            for (int i = 0; i < cardBackgrounds.Length; i++)
                if (cardBackgrounds[i] != null)
                    cardBackgrounds[i].color = i == SelectedIndex ? selectedCardColor : normalCardColor;
        }
    }
}
