using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class Наживка
{
    public Предмет предмет;
    public bool наживка;
    public float стоимость;
}

public class Краболовка : MonoBehaviour
{
    [Header("Наживка внутри краболовки")]
    public List<Наживка> наживки = new List<Наживка>();

    [Header("Список визуалов заполненности")]
    public List<ЗаполненностьКраболовки> заполненности = new List<ЗаполненностьКраболовки>();

    public const int max = 3;
    public GameObject краболовка; // ссылка на сам объект краболовки (можно оставить this)

    public МировоеВремя мировоеВремя;

    public List<Предмет> Крабы = new List<Предмет>();
    private const float МНОЖИТЕЛЬ_КРАБА = 1.6667f;
    private const float СМЕЩЕНИЕ_КРАБА = 0.6667f;


    [Header("⏱ Таймер ловли")]
   

    private Coroutine таймерЛовли;
    private const float МИНУТ_НА_КРАБА = 120f;

    public Slider slider;
    public bool Вода;
    public СохранениеИгровыхОбъектов объектов;
    private void Awake()
    {
        АвтоЗаполнитьПредметы();
        if (объектов == null)
        {
            GameObject go = GameObject.Find("Сохранение");
            if (go != null)
            {
                объектов = go.GetComponent<СохранениеИгровыхОбъектов>();
            }
            else
            {
                Debug.LogError("Объект 'Сохранение' не найден в сцене!");
            }
        }
    }
    public void Start()
    {
        GameObject объектМировогоВремени = GameObject.Find("МировоеВремя");

        if (объектМировогоВремени != null)
        {
            мировоеВремя = объектМировогоВремени.GetComponent<МировоеВремя>();

            if (мировоеВремя == null)
            {
                Debug.LogError("❌ На объекте 'МировоеВремя' нет компонента МировоеВремя");
            }
        }
        else
        {
            Debug.LogError("❌ Объект с именем 'МировоеВремя' не найден в иерархии");
        }
    }
   
    private bool ЕстьНаживка()
    {
        foreach (var н in наживки)
        {
            if (н.наживка)
                return true;
        }

        return false;
    }

    private void UpdateSlider(bool вВоде)
    {
        if (slider == null)
            return;

        int общееКоличествоНаживок = наживки.Count;
        int пойманныеКрабы = 0;

        foreach (var н in наживки)
            if (!н.наживка)
                пойманныеКрабы++;

        slider.minValue = 0;
        slider.maxValue = общееКоличествоНаживок;
        slider.value = пойманныеКрабы;

        // ✅ Новый вариант:
        // - В воде: слайдер виден только если есть хотя бы один слот (наживка или пойманный краб)
        // - На суше: слайдер виден только если есть пойманный краб
        bool активен = false;

        if (вВоде)
        {
            активен = общееКоличествоНаживок > 0 || пойманныеКрабы > 0;
        }
        else
        {
            активен = пойманныеКрабы > 0;
        }

        slider.gameObject.SetActive(активен);
    }
    private void АвтоЗаполнитьПредметы()
    {
        Крабы.Clear();

        // "" = вся папка Resources целиком
        Предмет[] предметы = Resources.LoadAll<Предмет>("");

       

        foreach (var p in предметы)
        {
           

            if (p.краб) // или любое другое условие
                Крабы.Add(p);
        }

      
    }

    private void OnTriggerStay(Collider other)
    {

        if (other.CompareTag("Вода"))
        {
            if (!Вода)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ПлюхМоря", transform.position);

                Вода = true;
            }
            if (таймерЛовли == null && ЕстьНаживка())
            {
                таймерЛовли = StartCoroutine(ТаймерКрабов());
            }


            UpdateSlider(true); // в воде = true
        }
    

        
        if (other.CompareTag("Предмет"))
        {
            ПредметВМире пвм = other.GetComponent<ПредметВМире>();

            if (наживки.Count >= max)
                return;

            if (пвм == null)
                return;

            // 🚫 УЖЕ ЗАБРАЛИ ДРУГОЙ КРАБОЛОВКОЙ
            if (пвм.ужеВКраболовке)
                return;

            пвм.ужеВКраболовке = true;

            if (
                (пвм.предмет.тип != Тип.Рыба && !пвм.предмет.Рыба)
                || пвм.предмет.краб
                || пвм.предмет.исключение
            )
            {
                return;
            }










            // ➕ Добавляем наживку
            наживки.Add(new Наживка
            {
                предмет = пвм.предмет,
                наживка = true,
                стоимость = пвм.цена

            });

            if (Вода && таймерЛовли == null)
            {
                таймерЛовли = StartCoroutine(ТаймерКрабов());
            }

            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Заправить", transform.position);
            // 🎨 Обновляем все визуалы
            foreach (var визуал in заполненности)
            {
                if (визуал != null)
                    визуал.Обновить(наживки, max);
            }
            UpdateSlider(false);
            // 🔖 Меняем тег на "Краболовка" после первой наживки
            if (наживки.Count == 1 && краболовка != null)
            {
                краболовка.tag = "Краболовка";
                
            }

            // 🗑 Убираем объект из мира
            Destroy(пвм.gameObject);

        }
       

    

    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Вода"))
        {
            Вода = false;

            if (таймерЛовли != null)
            {
                StopCoroutine(таймерЛовли);
                таймерЛовли = null;
            }

            UpdateSlider(false);
        }



    }


    private IEnumerator ТаймерКрабов()
    {
        float стартовоеВремя = мировоеВремя.текущееВремяВМинутах;

        while (true)
        {
            float текущее = мировоеВремя.текущееВремяВМинутах;
            float прошло = РазницаВремени(стартовоеВремя, текущее);

            if (прошло >= МИНУТ_НА_КРАБА)
            {
                ПопробоватьПойматьКраба();
                стартовоеВремя = текущее; // сброс на следующие 2 часа
            }

            yield return null; // кадр
        }
    }
    private float РазницаВремени(float from, float to)
    {
        if (to >= from)
            return to - from;

        return (1440f - from) + to;
    }

    private void ПопробоватьПойматьКраба()
    {
        if (!ЕстьНаживка())
            return;
        for (int i = 0; i < наживки.Count; i++)
        {
            if (!наживки[i].наживка)
                continue;

            float ценность = наживки[i].предмет.ценность;

            List<Предмет> подходящиеКрабы = new List<Предмет>();
            foreach (var краб in Крабы)
            {
                if (Mathf.Approximately(краб.ценность, ценность))
                    подходящиеКрабы.Add(краб);
            }

            if (подходящиеКрабы.Count == 0)
                return;

            Предмет выбранныйКраб = подходящиеКрабы[Random.Range(0, подходящиеКрабы.Count)];

            // 🔹 Меняем наживку на краба
            наживки[i].предмет = выбранныйКраб;
            наживки[i].наживка = false;

            // 🔹 Новая формула стоимости
            наживки[i].стоимость = наживки[i].стоимость * МНОЖИТЕЛЬ_КРАБА + СМЕЩЕНИЕ_КРАБА;

            UpdateSlider(false);
            Debug.Log($"🦀 Пойман краб (рандом): {выбранныйКраб.name}, стоимость = {наживки[i].стоимость}");

            foreach (var визуал in заполненности)
            {
                if (визуал != null)
                    визуал.Обновить(наживки, max);
            }

            return; // один краб за цикл
        }
    }


    public void ОчиститьКраболовку()
    {
        foreach (var н in наживки)
        {
            // если это уже пойманный краб (наживка == false)
            if (!н.наживка && н.предмет != null && н.предмет.Общийпредмет != null)
            {
                // позиция спавна около краболовки
                Vector3 позиция = transform.position + new Vector3(
                    Random.Range(-1f, 1f),
                    0.5f,
                    Random.Range(-1f, 1f)
                );

                // создаем объект
                GameObject спавн = Instantiate(н.предмет.ОбщийпредметДляРыбалки, позиция, Quaternion.identity);

                ПредметВМире пвм = спавн.GetComponent<ПредметВМире>();
                if (пвм != null)
                {
                    пвм.цена = н.стоимость;
                }

             
                // запускаем корутину для сброса тега через 0.3 сек
              
            }
        }
        Очистить();
        // очищаем внутренние списки и визуалы

    }

 

    // 🧹 Очистка краболовки
    public void Очистить()
    {
        объектов.СохранитьОбъекты();
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Очистить", transform.position);
        // очищаем список наживок
        наживки.Clear();

        // сбрасываем визуалы
        foreach (var визуал in заполненности)
        {
            if (визуал != null)
                визуал.Сброс();
        }
        UpdateSlider(false);
        // запускаем корутину для отложенной смены тега
        StartCoroutine(СбросТегаЧерезЗадержку(0.01f));
    }

    // Coroutine для задержки
    private IEnumerator СбросТегаЧерезЗадержку(float задержка)
    {
        yield return new WaitForSeconds(задержка);

        if (краболовка != null)
            краболовка.tag = "Предмет"; // или какой был исходный

       
       
    }
}