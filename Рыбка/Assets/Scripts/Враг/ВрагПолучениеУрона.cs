using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ВрагПолучениеУрона : MonoBehaviour
{
    [Header("Дополнительная реакция на удар")]
    public bool краснаяВспышкаПриУдаре;

    private sealed class СохранённыйБлокМатериала
    {
        public Renderer рендерер;
        public int индексМатериала;
        public MaterialPropertyBlock блок;
    }

    private readonly List<СохранённыйБлокМатериала> сохранённыеБлоки = new List<СохранённыйБлокМатериала>();
    private static readonly int цветБазы = Shader.PropertyToID("_BaseColor");
    private static readonly int цветLegacy = Shader.PropertyToID("_Color");

    [Header("Ссылки")]
    public ВрагПоявление враг;
    public ДвижениеВрага Дврага;
    public АтакаВрага атака;
    [Header("Кулдаун ранения")]

    public float таймерРанения = 0f;
    public bool вСтане = false;


    private Coroutine корутинаРанения;
    [Header("Слои")]
    public string слойВрага = "Враг";
    public string слойУрона = "Урон";
    [Header("Здоровье")]
    public МобЗдоровье здоровье;
    [Header("Смерть")]
    public bool смерть = false;
    private bool смертьЗапущена = false;


    public СтанХит станХит;
    void Start()
    {
        if (вСтане && таймерРанения > 0f)
        {
            StartCoroutine(ПродолжитьСтанПослеЗагрузки());
        }
    }
    IEnumerator ПродолжитьСтанПослеЗагрузки()
    {
        Дврага.состояние = СостояниеВрага.Ранен;
        if (краснаяВспышкаПриУдаре) ПоказатьВспышкуУрона();

        int слойУронID = LayerMask.NameToLayer(слойУрона);
        УстановитьСлойРекурсивно(gameObject, слойУронID);

        if (!станХит.оглушить)
        {
            Дврага.ПлавноСменитьАнимацию("Ранен", 0.05f);
        }

        // ждём оставшийся таймер
        yield return new WaitForSeconds(таймерРанения);

        // возвращаем слой
        int слойВрагID = LayerMask.NameToLayer(слойВрага);
        УстановитьСлойРекурсивно(gameObject, слойВрагID);

        вСтане = false;
        ВосстановитьЦветМодели();

        Дврага.состояние = Дврага.игрок != null
            ? СостояниеВрага.Движение
            : СостояниеВрага.Покой;
    }
    public void ПолучитьУрон(
     Transform источник,
     float силаОтталкивания,
     float силаПодбрасывания,
     float времяБезДвижения, float урон
 )
    {
        if (таймерРанения > 0f)
            return;
        if (враг.вПроцессеПоявления)
        {

            return; // полностью блокируем AI
        }
        if (корутинаРанения != null)
            StopCoroutine(корутинаРанения);

        Vector3 dir = (transform.position - источник.position).normalized;
        dir.y = 0f;

        корутинаРанения = StartCoroutine(
            Ранение(dir, силаОтталкивания, силаПодбрасывания, времяБезДвижения, урон)
        );
    }
    IEnumerator Ранение(
     Vector3 направление,
     float силаОтталкивания,
     float силаПодбрасывания,
     float времяБезДвижения,
     float урон
 )
    {
        // стоп атаки
        if (атака.корутинаАтаки != null)
            StopCoroutine(атака.корутинаАтаки);

        атака.атакует = false;
        вСтане = true;
        Дврага.состояние = СостояниеВрага.Ранен;
        таймерРанения = Mathf.Max(0f, времяБезДвижения);
        if (краснаяВспышкаПриУдаре) ПоказатьВспышкуУрона();

        здоровье.Урон(урон,false, true);

        int слойУронID = LayerMask.NameToLayer(слойУрона);
        УстановитьСлойРекурсивно(gameObject, слойУронID);

        Дврага.rb.velocity = Vector3.zero;

        if (!станХит.оглушить)
        {
            Дврага.ПлавноСменитьАнимацию("Ранен", 0.05f);
        }
        // 🔥 ТОЛЬКО АНИМАЦИЯ РАНЕНИЯ
      

        // ИИ остановлен состоянием ранения, но физический импульс дубинки сохраняется.
        Vector3 импульс =
            направление.normalized * силаОтталкивания +
            Vector3.up * силаПодбрасывания;
        Дврага.rb.AddForce(импульс, ForceMode.Impulse);

        // ⏳ ЖЁСТКИЙ СТАН
        yield return new WaitForSeconds(таймерРанения);

        // возврат слоя
        int слойВрагID = LayerMask.NameToLayer(слойВрага);
        УстановитьСлойРекурсивно(gameObject, слойВрагID);

        // ✅ ВЫХОД ИЗ СТАНА
        вСтане = false;
        ВосстановитьЦветМодели();

        Дврага.состояние = Дврага.игрок != null
            ? СостояниеВрага.Движение
            : СостояниеВрага.Покой;

        корутинаРанения = null;
    }

    private void ПоказатьВспышкуУрона()
    {
        ВосстановитьЦветМодели();
        Color красный = new Color(1f, 0.12f, 0.12f, 1f);
        Renderer[] рендереры = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer рендерер in рендереры)
        {
            if (рендерер == null) continue;
            Material[] материалы = рендерер.sharedMaterials;
            for (int i = 0; i < материалы.Length; i++)
            {
                Material материал = материалы[i];
                if (материал == null) continue;
                bool естьЦветБазы = материал.HasProperty(цветБазы);
                bool естьЦветLegacy = материал.HasProperty(цветLegacy);
                if (!естьЦветБазы && !естьЦветLegacy) continue;

                MaterialPropertyBlock исходный = new MaterialPropertyBlock();
                рендерер.GetPropertyBlock(исходный, i);
                сохранённыеБлоки.Add(new СохранённыйБлокМатериала
                {
                    рендерер = рендерер,
                    индексМатериала = i,
                    блок = исходный
                });

                MaterialPropertyBlock временный = new MaterialPropertyBlock();
                рендерер.GetPropertyBlock(временный, i);
                if (естьЦветБазы) временный.SetColor(цветБазы, красный);
                if (естьЦветLegacy) временный.SetColor(цветLegacy, красный);
                рендерер.SetPropertyBlock(временный, i);
            }
        }
    }

    private void ВосстановитьЦветМодели()
    {
        foreach (СохранённыйБлокМатериала сохранённый in сохранённыеБлоки)
        {
            if (сохранённый.рендерер != null)
                сохранённый.рендерер.SetPropertyBlock(сохранённый.блок, сохранённый.индексМатериала);
        }
        сохранённыеБлоки.Clear();
    }

    private void OnDisable()
    {
        ВосстановитьЦветМодели();
    }

    void УстановитьСлойРекурсивно(GameObject obj, int слой)
    {
        obj.layer = слой;

        foreach (Transform child in obj.transform)
        {
            УстановитьСлойРекурсивно(child.gameObject, слой);
        }
    }
    private void Update()
    {
        if (здоровье.текущееХП <= 0 && !смертьЗапущена)
        {
            смертьЗапущена = true;
            смерть = true;

            StartCoroutine(СмертьКороутина());
        }
    }
    IEnumerator СмертьКороутина()
    {
        GameObject игрок = GameObject.Find("Player");

        ПолучитьУрон(
                  игрок.transform,   // ✅ ИСТОЧНИК — ИГРОК
                  3,
                  4.5f,
                  0.3f, 0
              );
        // ❌ стоп всей логики
        атака.атакует = false;
        вСтане = true;
        Дврага.состояние = СостояниеВрага.Смерть;

        // ❌ стоп движения
        Дврага.rb.velocity = Vector3.zero;
        Дврага.rb.isKinematic = true;

        // ❌ отключаем коллайдеры
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        // 🎬 анимация смерти
        Дврага.ПлавноСменитьАнимацию("Смерть", 0.05f);

        // ⏳ ждём 3 секунды
        yield return new WaitForSeconds(3f);

        // 💀 удаляем объект
        Destroy(gameObject);
    }

}
