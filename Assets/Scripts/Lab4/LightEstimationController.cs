using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// ЛР4, завдання 2: адаптація віртуальних об'єктів до реального освітлення.
/// Вішається на Directional Light.
/// Підписується на ARCameraManager.frameReceived, з кожного кадру камери бере
/// args.lightEstimation і застосовує значення до світла сцени:
///   averageBrightness         -> light.intensity (+ розсіяне світло)
///   averageColorTemperature   -> light.colorTemperature
///   colorCorrection           -> light.color
///   mainLightDirection        -> light.transform.rotation
///   mainLightColor            -> light.color
///   mainLightIntensityLumens  -> light.intensity
///   ambientSphericalHarmonics -> RenderSettings.ambientProbe
/// Які саме параметри приходять - залежить від платформи і режиму:
///   ARCore, Ambient: averageBrightness + colorCorrection
///   ARCore, HDR:     mainLightDirection + mainLightColor + intensity + harmonics
///   ARKit:           averageBrightness + averageColorTemperature (+ HDR на нових пристроях)
/// </summary>
public class LightEstimationController : MonoBehaviour
{
    public enum Mode
    {
        Ambient,          // Ambient Intensity + Ambient Color
        EnvironmentalHDR  // Main Light Direction + Main Light Intensity + Ambient Spherical Harmonics
    }

    public ARCameraManager arCameraManager;   // Посилання на ARCameraManager (на AR Camera)
    public Light mainLight;                   // Світло, яким керує скрипт

    [Tooltip("Режим оцінки освітлення")]
    public Mode mode = Mode.Ambient;

    [Tooltip("averageBrightness (0..1) * multiplier = інтенсивність світла")]
    public float brightnessMultiplier = 2f;

    [Tooltip("Наскільки сильно підсилювати відтінок від colorCorrection (1 - як є)")]
    public float tintStrength = 2f;

    [Header("UI")]
    [Tooltip("Текст для виводу значень освітлення")]
    public TMP_Text infoText;

    [Tooltip("Квадрат, який показує поточний колір світла")]
    public Image colorSwatch;

    [Tooltip("Текст на кнопці перемикання режиму")]
    public TMP_Text modeButtonLabel;

    [Tooltip("Як часто писати значення в Debug.Log, сек")]
    public float logInterval = 1f;

    // Початкові значення - щоб повернути їх при зміні режиму
    private Quaternion defaultRotation;
    private Color defaultColor;
    private float defaultIntensity;
    private AmbientMode defaultAmbientMode;
    private Color defaultAmbientColor;
    private SphericalHarmonicsL2 defaultAmbientProbe;

    private float lastLogTime;

    private void Awake()
    {
        if (mainLight == null) mainLight = GetComponent<Light>();
        if (arCameraManager == null) arCameraManager = FindAnyObjectByType<ARCameraManager>();

        defaultRotation = mainLight.transform.rotation;
        defaultColor = mainLight.color;
        defaultIntensity = mainLight.intensity;
        defaultAmbientMode = RenderSettings.ambientMode;
        defaultAmbientColor = RenderSettings.ambientLight;
        defaultAmbientProbe = RenderSettings.ambientProbe;

        // Щоб працювала колірна температура світла
        GraphicsSettings.lightsUseLinearIntensity = true;
        GraphicsSettings.lightsUseColorTemperature = true;
    }

    private void OnEnable()
    {
        // Підписка на подію: викликається на кожен новий кадр камери
        if (arCameraManager != null)
            arCameraManager.frameReceived += OnCameraFrameReceived;
        ApplyMode();
    }

    private void OnDisable()
    {
        // Відписка - щоб не було викликів після вимкнення скрипта
        if (arCameraManager != null)
            arCameraManager.frameReceived -= OnCameraFrameReceived;
    }

    // On Click() кнопки "Світло: ..."
    public void ToggleMode()
    {
        mode = mode == Mode.Ambient ? Mode.EnvironmentalHDR : Mode.Ambient;
        ApplyMode();
    }

    private void ApplyMode()
    {
        if (arCameraManager != null)
        {
            arCameraManager.requestedLightEstimation = mode == Mode.Ambient
                ? LightEstimation.AmbientIntensity | LightEstimation.AmbientColor
                : LightEstimation.MainLightDirection | LightEstimation.MainLightIntensity
                  | LightEstimation.AmbientSphericalHarmonics;
        }

        ResetLighting();

        if (modeButtonLabel != null)
            modeButtonLabel.text = mode == Mode.Ambient ? "Світло: Ambient" : "Світло: HDR";
    }

    private void ResetLighting()
    {
        mainLight.transform.rotation = defaultRotation;
        mainLight.color = defaultColor;
        mainLight.intensity = defaultIntensity;
        mainLight.useColorTemperature = false;
        RenderSettings.ambientMode = defaultAmbientMode;
        RenderSettings.ambientLight = defaultAmbientColor;
        RenderSettings.ambientProbe = defaultAmbientProbe;
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        ARLightEstimationData estimation = args.lightEstimation;
        var sb = new StringBuilder();
        sb.AppendLine(mode == Mode.Ambient ? "Режим: Ambient" : "Режим: Environmental HDR");

        // 1. Загальна яскравість сцени (0 - темно, 1 - яскраво)
        if (estimation.averageBrightness.HasValue)
        {
            float brightness = estimation.averageBrightness.Value;
            mainLight.intensity = brightness * brightnessMultiplier;

            // Розсіяне світло теж темнішає / світлішає
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * brightness;

            sb.AppendLine($"Яскравість: {brightness:F2}  → intensity {mainLight.intensity:F2}");
        }
        else sb.AppendLine("Яскравість: недоступна");

        // 2. Колірна температура в Кельвінах (ARKit; на ARCore недоступна)
        if (estimation.averageColorTemperature.HasValue)
        {
            float colorTemperature = estimation.averageColorTemperature.Value;
            mainLight.useColorTemperature = true;
            mainLight.colorTemperature = colorTemperature;
            sb.AppendLine($"Колірна температура: {colorTemperature:F0} K");
        }
        else sb.AppendLine("Колірна температура: недоступна");

        // 3. Корекція кольору - підфарбовуємо світло під тон оточення
        if (estimation.colorCorrection.HasValue)
        {
            Color colorCorrection = estimation.colorCorrection.Value;
            // Підсилюємо відхилення від білого, щоб відтінок було помітно
            Color tint = Color.LerpUnclamped(Color.white, colorCorrection, tintStrength);
            tint.r = Mathf.Max(tint.r, 0f); tint.g = Mathf.Max(tint.g, 0f); tint.b = Mathf.Max(tint.b, 0f);
            tint.a = 1f;
            mainLight.color = tint;
            if (RenderSettings.ambientMode == AmbientMode.Flat)
                RenderSettings.ambientLight *= tint;
            sb.AppendLine($"Корекція кольору: {FormatColor(colorCorrection)}");
        }
        else sb.AppendLine("Корекція кольору: недоступна");

        // 4. Напрямок основного джерела світла
        if (estimation.mainLightDirection.HasValue)
        {
            Vector3 lightDirection = estimation.mainLightDirection.Value;
            mainLight.transform.rotation = Quaternion.LookRotation(lightDirection);
            sb.AppendLine($"Напрямок світла: {lightDirection:F2}");
        }
        else sb.AppendLine("Напрямок світла: недоступний");

        // 5. Колір основного світла
        if (estimation.mainLightColor.HasValue)
        {
            Color mainLightColor = estimation.mainLightColor.Value;
            mainLight.color = mainLightColor;
            sb.AppendLine($"Колір світла: {FormatColor(mainLightColor)}");
        }
        else sb.AppendLine("Колір світла: недоступний");

        // 6. Інтенсивність основного світла в люменах
        if (estimation.mainLightIntensityLumens.HasValue)
        {
            float mainLightIntensity = estimation.mainLightIntensityLumens.Value;
            if (estimation.averageMainLightBrightness.HasValue)
                mainLight.intensity = estimation.averageMainLightBrightness.Value;
            sb.AppendLine($"Інтенсивність: {mainLightIntensity:F0} лм");
        }
        else sb.AppendLine("Інтенсивність: недоступна");

        // 7. Сферичні гармоніки - розсіяне світло з усіх боків
        if (estimation.ambientSphericalHarmonics.HasValue)
        {
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientProbe = estimation.ambientSphericalHarmonics.Value;
            sb.AppendLine("Сферичні гармоніки: застосовано");
        }
        else sb.AppendLine("Сферичні гармоніки: недоступні");

        // Вивід у UI
        string report = sb.ToString();
        if (infoText != null)
            infoText.text = report;

        if (colorSwatch != null)
        {
            // Квадрат показує колір світла з урахуванням яскравості
            Color c = mainLight.useColorTemperature
                ? mainLight.color * Mathf.CorrelatedColorTemperatureToRGB(mainLight.colorTemperature)
                : mainLight.color;
            float k = Mathf.Clamp01(mainLight.intensity / Mathf.Max(brightnessMultiplier, 0.01f) + 0.15f);
            c *= k;
            c.a = 1f;
            colorSwatch.color = c;
        }

        // Вивід у консоль (раз на logInterval секунд, щоб не засмічувати лог)
        if (Time.time - lastLogTime >= logInterval)
        {
            lastLogTime = Time.time;
            Debug.Log("[LightEstimation]\n" + report);
        }
    }

    private static string FormatColor(Color c) => $"({c.r:F2}, {c.g:F2}, {c.b:F2})";
}
