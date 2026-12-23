using UnityEngine;

public class ТаскВытягивания : MonoBehaviour
{
    [Header("Камера")]
    public Camera playerCamera;
    [Range(5f, 45f)] public float уголВверх = 14f;
    [Range(5f, 45f)] public float уголВниз = 14f;
    [Range(5f, 45f)] public float уголПоворота = 16f;

    [Header("Чувствительность и удержание")]
    [Tooltip("Сколько времени нужно продолжать тянуть после достижения нужного угла.")]
    [Range(0.1f, 1.5f)] public float времяУдержания = 0.45f;
    [Tooltip("Небольшое окно, чтобы движение мыши ощущалось естественно.")]
    [Range(0f, 0.5f)] public float допускПаузы = 0.12f;

    private float предыдущийУголX, предыдущийУголY;
    private float прогрессВверх, прогрессВниз, прогрессВлево, прогрессВправо;
    private float паузаВверх, паузаВниз, паузаВлево, паузаВправо;
    private bool выполненоВверх, выполненоВниз, выполненоВлево, выполненоВправо;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        СброситьСтартовыеУглы();
    }

    private void Update()
    {
        if (playerCamera == null) return;

        float текущийX = playerCamera.transform.eulerAngles.x;
        float текущийY = playerCamera.transform.eulerAngles.y;
        float deltaX = Mathf.DeltaAngle(предыдущийУголX, текущийX);
        float deltaY = Mathf.DeltaAngle(предыдущийУголY, текущийY);
        предыдущийУголX = текущийX;
        предыдущийУголY = текущийY;

        // Считаем именно новое движение камеры после появления задания,
        // а не её абсолютный угол. Поэтому повторное задание в том же
        // направлении не ломается из-за того, что камера уже была повёрнута.
        ОбновитьНаправление(deltaX < -0.01f, -deltaX, уголВверх, ref прогрессВверх, ref паузаВверх, ref выполненоВверх);
        ОбновитьНаправление(deltaX > 0.01f, deltaX, уголВниз, ref прогрессВниз, ref паузаВниз, ref выполненоВниз);
        ОбновитьНаправление(deltaY < -0.01f, -deltaY, уголПоворота, ref прогрессВлево, ref паузаВлево, ref выполненоВлево);
        ОбновитьНаправление(deltaY > 0.01f, deltaY, уголПоворота, ref прогрессВправо, ref паузаВправо, ref выполненоВправо);
    }

    private void ОбновитьНаправление(bool нужноеДвижение, float величинаДвижения, float порогУгла,
        ref float прогресс, ref float пауза, ref bool готово)
    {
        if (готово) return;

        if (нужноеДвижение)
        {
            пауза = 0f;
            прогресс += величинаДвижения / Mathf.Max(порогУгла, 0.01f) * Time.deltaTime;
            if (прогресс >= времяУдержания) готово = true;
        }
        else
        {
            пауза += Time.deltaTime;
            if (пауза > допускПаузы)
            {
                прогресс = 0f;
                пауза = 0f;
            }
        }
    }

    public bool ВыполненоВверх() => ЗабратьРезультат(ref выполненоВверх, "вверх");
    public bool ВыполненоВниз() => ЗабратьРезультат(ref выполненоВниз, "вниз");
    public bool ВыполненоВлево() => ЗабратьРезультат(ref выполненоВлево, "влево");
    public bool ВыполненоВправо() => ЗабратьРезультат(ref выполненоВправо, "вправо");

    private bool ЗабратьРезультат(ref bool флаг, string направление)
    {
        if (!флаг) return false;
        флаг = false;
        Debug.Log($"[Рыбалка] Потянуть камеру {направление} — выполнено.");
        return true;
    }

    public void НачатьНовоеЗадание() => СброситьСтартовыеУглы();

    public void СброситьСтартовыеУглы()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return;

        предыдущийУголX = playerCamera.transform.eulerAngles.x;
        предыдущийУголY = playerCamera.transform.eulerAngles.y;
        прогрессВверх = прогрессВниз = прогрессВлево = прогрессВправо = 0f;
        паузаВверх = паузаВниз = паузаВлево = паузаВправо = 0f;
        выполненоВверх = выполненоВниз = выполненоВлево = выполненоВправо = false;
    }
}