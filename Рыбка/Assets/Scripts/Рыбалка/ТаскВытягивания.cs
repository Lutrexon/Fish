using UnityEngine;

public class ТаскВытягивания : MonoBehaviour
{
    [Header("Камера")]
    public Camera playerCamera;
    [Range(5f, 60f)] public float уголВверх = 18f;
    [Range(5f, 60f)] public float уголВниз = 18f;
    [Range(5f, 60f)] public float уголПоворота = 22f;

    private float стартовыйУголX;
    private float стартовыйУголY;
    private bool выполненоВверх, выполненоВниз, выполненоВлево, выполненоВправо;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        СброситьСтартовыеУглы();
    }

    private void Update()
    {
        if (playerCamera == null) return;
        float deltaX = Mathf.DeltaAngle(стартовыйУголX, playerCamera.transform.eulerAngles.x);
        float deltaY = Mathf.DeltaAngle(стартовыйУголY, playerCamera.transform.eulerAngles.y);

        // Не отбрасываем быстрые движения и не ограничиваем максимальный угол.
        if (!выполненоВверх && deltaX <= -уголВверх) выполненоВверх = true;
        if (!выполненоВниз && deltaX >= уголВниз) выполненоВниз = true;
        if (!выполненоВлево && deltaY <= -уголПоворота) выполненоВлево = true;
        if (!выполненоВправо && deltaY >= уголПоворота) выполненоВправо = true;
    }

    public bool ВыполненоВверх() => ЗабратьРезультат(ref выполненоВверх, "вверх");
    public bool ВыполненоВниз() => ЗабратьРезультат(ref выполненоВниз, "вниз");
    public bool ВыполненоВлево() => ЗабратьРезультат(ref выполненоВлево, "влево");
    public bool ВыполненоВправо() => ЗабратьРезультат(ref выполненоВправо, "вправо");

    private bool ЗабратьРезультат(ref bool флаг, string направление)
    {
        if (!флаг) return false;
        флаг = false;
        Debug.Log($"[Рыбалка] Поворот камеры {направление} засчитан.");
        return true;
    }

    public void НачатьНовоеЗадание() => СброситьСтартовыеУглы();

    public void СброситьСтартовыеУглы()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (playerCamera == null) return;
        стартовыйУголX = playerCamera.transform.eulerAngles.x;
        стартовыйУголY = playerCamera.transform.eulerAngles.y;
        выполненоВверх = выполненоВниз = выполненоВлево = выполненоВправо = false;
    }
}