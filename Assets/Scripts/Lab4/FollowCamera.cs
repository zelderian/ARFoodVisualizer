using UnityEngine;

/// <summary>
/// ЛР4, завдання 1: віртуальний об'єкт "слідує" за камерою.
/// Вішається на сам віртуальний об'єкт (префаб піци).
/// Поки isFollowing = true, об'єкт кожен кадр ставиться в точку, задану
/// зміщенням offset ВІДНОСНО камери, тож при русі й поворотах телефона
/// він залишається в тій самій позиції на екрані.
/// Режим вмикає / вимикає кнопка (скрипт CameraFollower на XR Origin).
/// </summary>
public class FollowCamera : MonoBehaviour
{
    [Tooltip("Камера AR. Якщо порожньо - призначається автоматично при створенні об'єкта (Camera.main)")]
    public Transform arCamera;

    [Tooltip("Зміщення відносно камери, метри: x - вправо, y - вгору, z - вперед")]
    public Vector3 offset = new Vector3(0f, -0.05f, 0.5f);

    [Tooltip("Плавність (0 - миттєво; більше значення - швидше наздоганяє камеру)")]
    public float smoothness = 8f;

    [Tooltip("Повертати об'єкт разом з камерою навколо вертикальної осі")]
    public bool rotateWithCamera = true;

    [Tooltip("Чи слідує об'єкт за камерою зараз")]
    public bool isFollowing;

    // Поворот об'єкта відносно напрямку камери: зберігає обертання жестом,
    // щоб під час слідування об'єкт не повертався у вихідне положення
    private Quaternion rotationOffset = Quaternion.identity;
    private bool wasFollowing;

    private void Awake()
    {
        if (arCamera == null && Camera.main != null)
            arCamera = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (!isFollowing || arCamera == null)
        {
            wasFollowing = false;
            return;
        }

        // Щойно увімкнули слідування - запам'ятовуємо поточний поворот об'єкта
        if (!wasFollowing)
        {
            rotationOffset = Quaternion.Inverse(CameraYaw()) * transform.rotation;
            wasFollowing = true;
        }

        Vector3 targetPosition = arCamera.position
                                 + arCamera.forward * offset.z
                                 + arCamera.right * offset.x
                                 + arCamera.up * offset.y;

        Quaternion targetRotation = CameraYaw() * rotationOffset;

        if (smoothness <= 0f)
        {
            transform.SetPositionAndRotation(targetPosition, targetRotation);
            return;
        }

        float t = 1f - Mathf.Exp(-smoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, t);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
    }

    /// <summary>
    /// Обертання жестом під час слідування: delta - поворот у світових координатах.
    /// Додаємо його до rotationOffset, щоб LateUpdate не скасовував обертання.
    /// </summary>
    public void AddRotation(Quaternion delta)
    {
        Quaternion yaw = CameraYaw();
        rotationOffset = Quaternion.Inverse(yaw) * delta * yaw * rotationOffset;
        transform.rotation = delta * transform.rotation;
    }

    private Quaternion CameraYaw()
    {
        return rotateWithCamera && arCamera != null
            ? Quaternion.Euler(0f, arCamera.eulerAngles.y, 0f)
            : Quaternion.identity;
    }
}
