using UnityEngine;

public class Характеристики : MonoBehaviour
{
    [Header("Основные хар-ки")]
    [Range(0, 250)]
    public float Привлекательность = 0f;
    [Range(0, 250)]
    public float Удача = 0f;
    [Range(0, 100)]
    public float Бедствие = 0f;
    [Range(0, 1000)]
    public float Мастерство = 0f;
    [Range(1, 10)]
    public float МультиКрюк = 1f;
    [Range(0, 100)]
    public float МножительЗолота = 0f;
    [Range(0, 300)]
    public float Свежесть = 0f;


    [Header("Составляющие времени поклёвки")]
    public float базовоеВремя = 120f;
    public float минВремя = 30f;

    [Header("Максимальное влияние хар-к")]
    [Range(0f, 1f)]
    public float maxСниженияПривлекательности = 0.5f; // 50%
    [Range(0f, 1f)]
    public float maxСниженияУдачи = 0.2f; // 20%

    [Header("Отображение текущего времени")]
    [SerializeField] public float текущееВремя;

    [Header("Шанс провала ловли")]
    [Range(0f, 1f)]
    [SerializeField] private float шансПровала = 0f; // отображаем в инспекторе

    [Header("Моды")]
    public МоделлерЛовли моделлер;

    private void OnValidate()
    {
        if (моделлер != null)
            текущееВремя = моделлер.ВычислитьВремяПоклёвки();

        шансПровала = моделлер.ВычислитьШансПровалаИнспектор();
    }

    // функция вычисления шанса провала
   

    // публичное свойство для доступа извне
    public float ШансПровала => шансПровала;


}