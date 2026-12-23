using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEditor;

public class ПредметВМире : MonoBehaviour
{
    [Header("Ссылка на данные предмета")]
    public Предмет предмет;
    public int количество = 1;
    public float цена;
    public float вес;
    public float урон;
    public bool неПродаётся;


    // ⚡ Новый флаг — предмет уже подбирается
    [HideInInspector]
    public bool подбирается;
    public bool помеченный;

    Collider _collider;
    private Vector3 базовыйScale;
    public float МиниРазмер = 1;
    public float МаксРазмер = 1.5f;

    public float Прочность;
    public bool Земля;
    public float ВремяГниения;
    public float ВремяГниенияМакс;
    public Slider slider;
    [HideInInspector] public bool ужеВКраболовке = false;
    [Header("Префаб для замены после гниения")]
    public GameObject PrefabГниль;
    public bool Гниль;
    public МобЗдоровье здоровье;
    public bool гниениеЗапущено;
    public bool Свежий;

    [Header("Свежесть от модификаторов")]
    public float применённаяСвежесть = 0f;
    private Характеристики харки;
    [Header("Урон от веса (только для рыбы)")]
    [Range(0f, 0.5f)]
    public float МаксБонусУронаОтВеса = 0.25f; // 15% максимум
    [HideInInspector]
    public bool загруженИзСохранения = false;
    private void Awake()
    {
        _collider = GetComponent<Collider>();
        базовыйScale = transform.localScale;

        // Автоматически включаем подсветку для каждого мирового предмета.
        // Компонент сам создаёт белые накладки для всех MeshRenderer/SkinnedMeshRenderer
        // в иерархии предмета и показывает только закрытые препятствиями фрагменты.
        if (GetComponent<ПодсветкаПредметаСквозьПрепятствия>() == null)
            gameObject.AddComponent<ПодсветкаПредметаСквозьПрепятствия>();
    }

    private void Start()
    {
        slider.gameObject.SetActive(false);

        if (!загруженИзСохранения)
        {
            ВремяГниенияМакс = ВремяГниения;
        }

        НайтиХарактеристики();
        ПрименитьСвежесть();

        ОбновитьРазмерПоВесу();
        РассчитатьУронОтВеса();
    }
    private void РассчитатьУронОтВеса()
    {
        if (предмет == null) return;
        if (предмет.вид != Вид.Рыба) return;

        float минВес = предмет.МинВес;
        float максВес = предмет.МаксВес;

        if (максВес <= минВес) return;

        // базовый урон = урон предмета (соответствует мин весу)
        float базовыйУрон = предмет.Урон;

        // нормализация веса (0..1)
        float t = Mathf.InverseLerp(минВес, максВес, вес);

        // бонус в процентах
        float бонусПроцент = t * МаксБонусУронаОтВеса;

        // финальный урон
        урон = базовыйУрон * (1f + бонусПроцент);
    }
    private void НайтиХарактеристики()
    {
        GameObject модМоре = GameObject.Find("Мод+Море");
        if (модМоре != null)
        {
            харки = модМоре.GetComponent<Характеристики>();
        }
    }

    private void ПрименитьСвежесть()
    {
        if (харки == null) return;

        float новаяСвежесть = харки.Свежесть; // допустим 25 = +25%
        float дельта = новаяСвежесть - применённаяСвежесть;

        if (Mathf.Approximately(дельта, 0f)) return;

        float множитель = дельта / 100f;

        float добавка = ВремяГниенияМакс * множитель;

        ВремяГниения += добавка;
        ВремяГниенияМакс += добавка;

        применённаяСвежесть = новаяСвежесть;
    }
    private void Update()
    {
        if (Гниль)
        {
            ПрименитьСвежесть();
            if (ВремяГниения <= 0)
            {
                slider.gameObject.SetActive(false);
               
                if (!гниениеЗапущено)
                {
                    гниениеЗапущено = true;
                    МетаморфозаВГниль();
                }
                return;
            }
            else
            {
                if(здоровье == null)
                {
                    slider.gameObject.SetActive(true);
                }
               

            }
            
        }

        if (здоровье != null)
        {
            if (здоровье.текущееХП > 0)
            {

                return;
            }
            else
            {
                slider.gameObject.SetActive(true);
            }

        }

        if (!Гниль) return;

        if (здоровье != null && здоровье.текущееХП > 0) return;

        if (ВремяГниения <= 0f)
        {
            if (!гниениеЗапущено)
            {
                гниениеЗапущено = true;
                МетаморфозаВГниль();
            }
           
        }

        ВремяГниения -= Time.deltaTime;
        ОбновитьСлайдерГниения(ВремяГниения, ВремяГниенияМакс);
    }
    public void ОбновитьРазмерПоВесу()
    {
        if (предмет == null) return;
        if (предмет.вид != Вид.Рыба) return;

        float разница = вес - предмет.МинВес;
        if (разница < 0) разница = 0;

        float множитель = ПолучитьМножительПоВесу(); // ⚡ здесь учитываем единицу измерения
        float добавка = разница * множитель;

        float scale = 1 + добавка;
        scale = Mathf.Clamp(scale, МиниРазмер, МаксРазмер);

        transform.localScale = базовыйScale * scale;
    }



 
    private float ПолучитьМножительПоВесу()
    {
        switch (предмет.Вес)
        {
            case Вес.Гр: return 0.02f;      // маленькое увеличение
            case Вес.Кг: return 0.05f;      // заметное
            case Вес.Цн: return 0.1f;       // почти предел
            case Вес.Тн: return 0.15f;      // максимум
            default: return 0.05f;
        }
    }

    public void ОбновитьСлайдерГниения(float текущееВремя, float времяМакс)
    {
        ВремяГниения = текущееВремя;

        if (slider != null && времяМакс > 0f)
        {
            // 0 = свежий, 1 = полностью сгнил
            slider.value = Mathf.Clamp01(1f - (текущееВремя / времяМакс));
        }
    }



    public void МетаморфозаВГниль()
    {
        if (PrefabГниль == null)
        {
            Debug.LogError("PrefabГниль не назначен!");
            return;
        }

        // сохраняем transform
        Vector3 позиция = transform.position;
        Quaternion вращение = transform.rotation;
        Vector3 масштаб = transform.localScale;
        Transform родитель = transform.parent;

        GameObject новый;

#if UNITY_EDITOR
        новый = (GameObject)PrefabUtility.InstantiatePrefab(PrefabГниль, родитель);
#else
    новый = Instantiate(PrefabГниль, позиция, вращение, родитель);
#endif

        новый.transform.position = позиция;
        новый.transform.rotation = вращение;
        новый.transform.localScale = масштаб;

        // ===== ПЕРЕДАЧА ДАННЫХ =====
        ПредметВМире новыйПредмет = новый.GetComponent<ПредметВМире>();
        if (новыйПредмет != null)
        {
            // вес
            новыйПредмет.вес = вес;

            // мин / макс вес из ScriptableObject
            if (предмет != null && новыйПредмет.предмет != null)
            {
                новыйПредмет.МиниРазмер = МиниРазмер;
                новыйПредмет.МаксРазмер = МаксРазмер;
            }

            // цена / 1.5, но не ниже 0
            float новаяЦена = цена / 4.5f;
            новыйПредмет.цена = Mathf.Max(0f, новаяЦена);
        }

        Destroy(gameObject);
    }


    public void Установить(Предмет п, int кол)
    {
        предмет = п;
        количество = кол;
        помеченный = true;
    
    }

    // ⚡ Вызываем при начале подбора
    public void ПометитьКакПодобранный()
    {
        подбирается = true;

        if (_collider != null)
            _collider.enabled = false;  // чтобы Raycast НЕ видел объект
    }
}