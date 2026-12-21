using UnityEngine;
using System.Collections;

public class Дубинка : MonoBehaviour
{
    [Header("Ссылки")]
    public Animator аниматор;
    public СлайдерСтамины стамина;

    [Header("Настройки")]
    public string[] именаАнимаций = { "Hit", "Hit2" };
    public string idleАнимация = "Idle";
    public СкриптДляНажатияНаКлавиши скрипт;
    public float времяУдара = 0.3f;
    public float плавностьВозврата = 0.15f;
    public float скоростьПлавногоЦвета = 5f;

    [Header("Цвета")]
    public Color низкаяСтаминаЦвет = Color.yellow;
    public Color критическаяСтаминаЦвет = Color.red;

    [Header("Материалы для покраснения")]
    public Material[] материалыДляПокраснения;

    private Color[] исходныеЦвета;
    private Coroutine текущаяАтака;
    private int текущийИндекс = 0;
    public СтопДляИнвентаря инвентарь;
    [Header("Коллайдер удара")]
    public BoxCollider боксколайдер;
    void Start()
    {
        исходныеЦвета = new Color[материалыДляПокраснения.Length];
        for (int i = 0; i < материалыДляПокраснения.Length; i++)
        {
            if (материалыДляПокраснения[i] != null)
                исходныеЦвета[i] = материалыДляПокраснения[i].color;
        }
        боксколайдер.enabled = false;
    }

    void Update()
    {
        if (инвентарь.Стоп)
        {
            return;
        }
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
        {


            if (стамина != null && стамина.текущаяСтамина < стамина.расходЗаУдар)
                return;

            if (текущаяАтака != null)
                StopCoroutine(текущаяАтака);

            текущаяАтака = StartCoroutine(Удар());
        }

        ОбновитьЦвет();
    }

    IEnumerator Удар()
    {
        // Включаем хитбокс
        if (боксколайдер != null)
            боксколайдер.enabled = true;

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗамахДубинки", transform.position);

        if (стамина != null)
            стамина.ПотратитьСтамину(стамина.расходЗаУдар);

        string выбранная = именаАнимаций[текущийИндекс];
        текущийИндекс = (текущийИндекс + 1) % именаАнимаций.Length;

        аниматор.Play(выбранная, 0, 0f);

        // 🔥 УДАР ДЛИТСЯ 0.7 СЕК — КОЛЛАЙДЕР АКТИВЕН
        yield return new WaitForSeconds(0.7f);

        // ❌ Выключаем хитбокс
        if (боксколайдер != null)
            боксколайдер.enabled = false;

        // Возврат в idle
        аниматор.CrossFade(idleАнимация, плавностьВозврата, 0, 0f);
        yield return new WaitForSeconds(плавностьВозврата + 0.05f);

        текущаяАтака = null;
    }

    void ОбновитьЦвет()
    {
        if (стамина == null || материалыДляПокраснения.Length == 0) return;

        float четверть = стамина.максСтамина * 0.25f;
        float половина = стамина.максСтамина * 0.5f;

        for (int i = 0; i < материалыДляПокраснения.Length; i++)
        {
            if (материалыДляПокраснения[i] == null) continue;

            Color baseColor = исходныеЦвета[i];
            Color overlay = Color.clear; // накладываемый цвет
            float alpha = 0f;

            if (стамина.текущаяСтамина <= четверть)
            {
                // Красный накладывается, прозрачность растет от 0 до 1
                overlay = критическаяСтаминаЦвет;
                alpha = Mathf.InverseLerp(0f, четверть, стамина.текущаяСтамина);
            }
            else if (стамина.текущаяСтамина <= половина)
            {
                // Переход от красного к желтому
                float t = Mathf.InverseLerp(четверть, половина, стамина.текущаяСтамина);
                overlay = Color.Lerp(критическаяСтаминаЦвет, низкаяСтаминаЦвет, t);
                alpha = 1f; // полностью видимое наложение
            }
            else
            {
                overlay = Color.clear;
                alpha = 0f; // дефолт
            }

            // Смешиваем с базовым цветом с прозрачностью
            Color targetColor = Color.Lerp(baseColor, overlay, alpha);

            // Плавное изменение
            материалыДляПокраснения[i].color = Color.Lerp(материалыДляПокраснения[i].color, targetColor, Time.deltaTime * скоростьПлавногоЦвета);
        }
    }
    void OnApplicationQuit()
    {
        СбросЦвета();
    }

    void OnDisable()
    {
        СбросЦвета();
    }

    private void СбросЦвета()
    {
        for (int i = 0; i < материалыДляПокраснения.Length; i++)
        {
            if (материалыДляПокраснения[i] != null)
                материалыДляПокраснения[i].color = исходныеЦвета[i];
        }
    }
}