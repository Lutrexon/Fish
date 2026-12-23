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

    private float стартовыйУголX, стартовыйУголY;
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
        float dx = Mathf.DeltaAngle(стартовыйУголX, playerCamera.transform.eulerAngles.x);
        float dy = Mathf.DeltaAngle(стартовыйУголY, playerCamera.transform.eulerAngles.y);
        ОбновитьНаправление(dx <= -уголВверх, ref прогрессВверх, ref паузаВверх, ref выполненоВверх);
        ОбновитьНаправление(dx >= уголВниз, ref прогрессВниз, ref паузаВниз, ref выполненоВниз);
        ОбновитьНаправление(dy <= -уголПоворота, ref прогрессВлево, ref паузаВлево, ref выполненоВлево);
        ОбновитьНаправление(dy >= уголПоворота, ref прогрессВправо, ref паузаВправо, ref выполненоВправо);
    }

    private void ОбновитьНаправление(bool заПорогом, ref float прогресс, ref float пауза, ref bool готово)
    {
        if (готово) return;
        if (заПорогом)
        {
            пауза = 0f;
            прогресс += Time.deltaTime;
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
        стартовыйУголX = playerCamera.transform.eulerAngles.x;
        стартовыйУголY = playerCamera.transform.eulerAngles.y;
        прогрессВверх = прогрессВниз = прогрессВлево = прогрессВправо = 0f;
        паузаВверх = паузаВниз = паузаВлево = паузаВправо = 0f;
        выполненоВверх = выполненоВниз = выполненоВлево = выполненоВправо = false;
    }
}