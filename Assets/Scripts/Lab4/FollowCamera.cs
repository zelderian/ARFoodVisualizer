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

    private void Awake()
    {
        if (arCamera == null && Camera.main != null)
            arCamera = Camera.main.transform;
    }

    // LateUpdate - після того, як AR-система оновила позицію камери в цьому кадрі
    private void LateUpdate()
    {
        if (!isFollowing || arCamera == null)
            return;

        // Позиція відносно камери:
        // arCamera.position     - звідки відраховуємо (сама камера)
        // arCamera.forward * z  - на скільки метрів перед камерою
        // arCamera.right   * x  - на скільки вправо (мінус - вліво)
        // arCamera.up      * y  - на скільки вгору  (мінус - вниз)
        Vector3 targetPosition = arCamera.position
                                 + arCamera.forward * offset.z
                                 + arCamera.right * offset.x
                                 + arCamera.up * offset.y;

        // Орієнтація: повертаємо тільки навколо вертикальної осі (кут Y камери),
        // щоб піца лишалась горизонтальною. Без повороту - Quaternion.identity.
        Quaternion targetRotation = rotateWithCamera
            ? Quaternion.Euler(0f, arCamera.eulerAngles.y, 0f)
            : Quaternion.identity;

        if (smoothness <= 0f)
        {
            transform.SetPositionAndRotation(targetPosition, targetRotation);
            return;
        }

        // Згладжування: без нього об'єкт тремтить разом з дрібними рухами руки.
        // Vector3.Lerp - лінійна інтерполяція позиції,
        // Quaternion.Slerp - сферична інтерполяція обертання.
        float t = 1f - Mathf.Exp(-smoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, t);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
    }
}
