using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class ВизуализаторПолей : MonoBehaviour
{
    [Header("4 организатора, за которыми следим")]
    public ОрганизаторИнвентаря[] организаторы = new ОрганизаторИнвентаря[4];

    [Header("Префаб визуальной карточки")]
    public GameObject префабКарточки;

    [Header("Контейнер, куда спавним карточки")]
    public Transform контейнер;

    [Header("Максимальное число отображаемых записей")]
    public int максимумКарточек = 4;

    [Header("Время жизни карточки")]
    public float времяЖизни = 2f;

    [Header("Иконки по типам")]
    public Sprite иконкаПредмет;
    public Sprite иконкаРыба;
    public Sprite иконкаАртефакт;
    public Sprite иконкаЗдоровье;


    [Header("Префаб карточки ачивки")]
    public GameObject префабКарточкиАчивки;

    [Header("Время жизни карточки ачивки")]
    public float времяЖизниАчивки = 4f;

    public Transform Игрок;

    private readonly List<GameObject> карточки = new List<GameObject>();



    private GameObject текущаяКарточкаУрона;
    private Coroutine корутинаУдаленияУрона;
    private float накопленныйУрон;

    void OnDisable()
    {
        СменитьЯзыкКарточки();
    }
    void OnEnable()
    {
        СменитьЯзыкКарточки();
    }
    public void СменитьЯзыкКарточки()
    {
        foreach (var карточка in карточки)
        {
            if (карточка == null) continue;

            // Находим компоненты TMP для названия и описания
            var название = карточка.transform.Find("Название")?.GetComponent<TextMeshProUGUI>();
            var описание = карточка.transform.Find("Panel/Описание")?.GetComponent<TextMeshProUGUI>();

            if (название == null && описание == null) continue;

            // Получаем ссылку на ScriptableObject ачивки
            var slot = карточка.GetComponent<ЛокализацияКарточки>();
            if (slot == null) continue;

            // Берем правильную локализацию
            Локализация лок;
            if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
                лок = slot.ачивка.en;
            else
                лок = slot.ачивка.ru;

            // Применяем текст
            if (название != null) название.text = лок.название;
            if (описание != null) описание.text = лок.описание;
        }
    }


    public void СоздатьКарточкуАчивки(Ачивка ачивка)
    {
        if (карточки.Count >= максимумКарточек)
        {
            GameObject старая = карточки[0];
            карточки.RemoveAt(0);
            StartCoroutine(УдалитьСАнимацией(старая));
        }
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Ачивка", Игрок.transform.position);

        int index = Mathf.Max(0, контейнер.childCount - 1);

        GameObject новая = Instantiate(префабКарточкиАчивки, контейнер);
        новая.transform.SetSiblingIndex(index);

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)контейнер);

        RectTransform rect = новая.GetComponent<RectTransform>();
       

        // ЛОКАЛИЗАЦИЯ
        Локализация лок;

        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
            лок = ачивка.en;
        else
            лок = ачивка.ru;

        // НАЗВАНИЕ
        var название = новая.transform.Find("Спавн/Название")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (название != null)
            название.text = лок.название;

        // ОПИСАНИЕ
        var описание = новая.transform.Find("Спавн/Panel/Описание")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (описание != null)
            описание.text = лок.описание;

     

        // ИКОНКА ПРЕДМЕТА = ИКОНКА АЧИВКИ
        var iconter = новая.transform.Find("Спавн/Panel/ИконкаПредмета")?.GetComponent<Image>();
        if (iconter != null)
            iconter.sprite = ачивка.иконка;



        if (название != null)
        {
            название.text = лок.название;
            StartCoroutine(ПереливаниеТекстаСВспышкой(название));
        }

        карточки.Add(новая);

        StartCoroutine(АвтоУдалениеАчивки(новая));
    }

   
    private IEnumerator АвтоУдалениеАчивки(GameObject карточка)
    {
        yield return new WaitForSecondsRealtime(времяЖизниАчивки);

        if (карточка != null)
        {
            карточки.Remove(карточка);

            RectTransform rect = карточка.GetComponent<RectTransform>();
            StartCoroutine(АнимацияУезда(rect));
        }
    }

    private void Start()
    {
        foreach (var орг in организаторы)
        {
            if (орг != null)
                орг.onДобавленПредмет += НаДобавлениеПредмета;
        }
    }

    private void OnDestroy()
    {
        foreach (var орг in организаторы)
        {
            if (орг != null)
                орг.onДобавленПредмет -= НаДобавлениеПредмета;
        }
    }


    private void НаДобавлениеПредмета(Предмет предмет, int количество, bool неПродаётся)
    {
        СоздатьКарточку(предмет, неПродаётся);
    }


    private void СоздатьКарточку(Предмет предмет, bool неПродаётся)
    {
        // Если перебор — удаляем первую
        if (карточки.Count >= максимумКарточек)
        {
            GameObject старая = карточки[0];
            карточки.RemoveAt(0);
            StartCoroutine(УдалитьСАнимацией(старая));
        }

        // Создаём новую карточку
        GameObject новая = Instantiate(префабКарточки, контейнер);
        новая.transform.SetAsLastSibling();

        // ТЕКСТ
        var локал = новая.GetComponent<ЛокализацияКарточки>();
        if (локал != null)
            локал.Установить(предмет, неПродаётся);

        // ИКОНКА
        var icon = новая.transform.Find("Иконка")?.GetComponent<Image>();
        if (icon != null)
            icon.sprite = ПолучитьИконкуПоТипу(предмет.тип);

        var iconter = новая.transform.Find("Panel/ИконкаПредмета")?.GetComponent<Image>();
        if (iconter != null)
        {
            iconter.sprite = предмет.иконка;
            if (неПродаётся) СоздатьМеткуНовогоПредмета(iconter.transform);
        }

        карточки.Add(новая);

        // запустим авто-удаление карточки
        StartCoroutine(АвтоУдаление(новая));
    }
    private void СоздатьМеткуНовогоПредмета(Transform родитель)
    {
        var объект = new GameObject("МеткаNEW", typeof(RectTransform), typeof(Image), typeof(TextMeshProUGUI));
        объект.transform.SetParent(родитель, false);
        var фон = объект.GetComponent<Image>();
        фон.color = new Color(0.12f, 0.55f, 0.28f, 1f);
        фон.raycastTarget = false;
        var текст = объект.GetComponent<TextMeshProUGUI>();
        текст.text = "NEW";
        текст.fontSize = 16;
        текст.fontStyle = FontStyles.Bold;
        текст.alignment = TextAlignmentOptions.Center;
        текст.color = Color.white;
        текст.raycastTarget = false;
        var rt = объект.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(8f, 8f);
        rt.sizeDelta = new Vector2(52f, 24f);
    }

    public void СоздатьКарточкуВКрасном(Предмет предмет, int количество)
    {
        GameObject новая = Instantiate(префабКарточки, контейнер);
        новая.transform.SetAsLastSibling();

        // ТЕКСТ
        var локал = новая.GetComponent<ЛокализацияКарточки>();
        if (локал != null)
            локал.Установить(предмет);

        // Меняем цвет текста на красный
        var text = новая.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (text != null)
            text.color = Color.red;

        // ИКОНКА
        var icon = новая.transform.Find("Иконка")?.GetComponent<Image>();
        if (icon != null)
            icon.sprite = ПолучитьИконкуПоТипу(предмет.тип);

        var iconter = новая.transform.Find("Panel/ИконкаПредмета")?.GetComponent<Image>();
        if (iconter != null)
            iconter.sprite = предмет.иконка;

        карточки.Add(новая);

       

        // авто-удаление как обычно
        StartCoroutine(АвтоУдаление(новая));
    }



    private IEnumerator АвтоУдаление(GameObject карточка)
    {
        yield return new WaitForSecondsRealtime(времяЖизни);

        if (карточка != null)
        {
            карточки.Remove(карточка);
            StartCoroutine(УдалитьСАнимацией(карточка));
        }
    }


    private IEnumerator УдалитьСАнимацией(GameObject obj)
    {
        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg == null) cg = obj.AddComponent<CanvasGroup>();

        float t = 0f;
        const float dur = 0.3f;

        while (t < dur)
        {
            t += Time.deltaTime;
            cg.alpha = 1f - t / dur;
            yield return null;
        }

        Destroy(obj);
    }
    public void СоздатьКарточкуУрона(float урон, float оставшеесяХП)
    {
        накопленныйУрон += урон;

        // ЕСЛИ УЖЕ ЕСТЬ — ОБНОВЛЯЕМ
        if (текущаяКарточкаУрона != null)
        {
            ОбновитьКарточкуУрона(оставшеесяХП);
            ПерезапуститьТаймерУдаления();
            return;
        }

        // СОЗДАЁМ НОВУЮ
        GameObject новая = Instantiate(префабКарточки, контейнер);
        новая.transform.SetAsLastSibling();

        текущаяКарточкаУрона = новая;

        // скрываем обычный текст
        Transform обычныйТекст = новая.transform.Find("Panel/Text (TMP)");
        if (обычныйТекст != null)
            обычныйТекст.gameObject.SetActive(false);

        // включаем блок урона
        Transform уронТрансформ = новая.transform.Find("Panel/Урон");
        if (уронТрансформ != null)
            уронТрансформ.gameObject.SetActive(true);

        // иконка
        var icon = новая.transform.Find("Иконка")?.GetComponent<Image>();
        if (icon != null)
            icon.sprite = иконкаЗдоровье;

        var iconter = новая.transform.Find("Panel/ИконкаПредмета")?.GetComponent<Image>();
        if (iconter != null)
            iconter.enabled = false;

        карточки.Add(новая);

        ОбновитьКарточкуУрона(оставшеесяХП);
        ПерезапуститьТаймерУдаления();
    }
    private void ПерезапуститьТаймерУдаления()
    {
        if (корутинаУдаленияУрона != null)
            StopCoroutine(корутинаУдаленияУрона);

        корутинаУдаленияУрона = StartCoroutine(УдалитьКарточкуУрона());
    }
    private IEnumerator УдалитьКарточкуУрона()
    {
        yield return new WaitForSecondsRealtime(времяЖизни);

        if (текущаяКарточкаУрона != null)
        {
            карточки.Remove(текущаяКарточкаУрона);
            StartCoroutine(УдалитьСАнимацией(текущаяКарточкаУрона));
        }

        текущаяКарточкаУрона = null;
        накопленныйУрон = 0f;
    }
    private void ОбновитьКарточкуУрона(float оставшеесяХП)
    {
        if (текущаяКарточкаУрона == null) return;

        var уронТекст = текущаяКарточкаУрона
            .transform.Find("Panel/Урон")
            ?.GetComponent<TMPro.TextMeshProUGUI>();

        if (уронТекст == null) return;

        string dmgStr = накопленныйУрон.ToString("0.##");
        string hpStr = оставшеесяХП.ToString("0.##");

        уронТекст.text = $"-{dmgStr} HP    ({hpStr} HP)";
        уронТекст.color = Color.red;
    }
    private IEnumerator АнимацияУезда(RectTransform rect)
    {
        float duration = 0.4f;
        float time = 0f;

        CanvasGroup cg = rect.GetComponent<CanvasGroup>();
        if (cg == null) cg = rect.gameObject.AddComponent<CanvasGroup>();

        Vector2 startPos = rect.anchoredPosition;
        Vector2 targetPos = startPos + new Vector2(Screen.width, 0f);

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = time / duration;
            t = Mathf.Pow(t, 3f); // плавное ускорение

            rect.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
            cg.alpha = 1f - t;

            yield return null;
        }

        Destroy(rect.gameObject);
    }

    private IEnumerator ПереливаниеТекстаСВспышкой(TextMeshProUGUI text)
    {
        float speed = 2f;             // скорость переливания после вспышки
        float flashDuration = 0.15f;  // время яркой вспышки
        float t = 0f;
        float elapsed = 0f;

        text.enableVertexGradient = true;
        text.fontMaterial.EnableKeyword("UNDERLAY_ON"); // включаем подложку (glow)
        float originalGlow = text.fontMaterial.GetFloat(ShaderUtilities.ID_UnderlaySoftness);
        Color originalGlowColor = text.fontMaterial.GetColor(ShaderUtilities.ID_UnderlayColor);

        // ===== Фаза сверхновой =====
        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(elapsed / flashDuration);

            // Яркий белый свет
            Color flashColor = Color.white;
            text.colorGradient = new VertexGradient(flashColor, flashColor, flashColor, flashColor);

            // Glow вокруг букв
            float glowIntensity = Mathf.Lerp(0f, 1f, 1f - Mathf.Pow(1f - alpha, 3f));
            text.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, glowIntensity * 0.5f);
            text.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, Color.white);

            yield return null;
        }

        // ===== Плавное переливание =====
        t = Random.Range(0f, Mathf.PI * 2f); // случайная фаза
        while (text != null)
        {
            t += Time.unscaledDeltaTime * speed;

            float wave = (Mathf.Sin(t) + 1f) * 0.5f; // 0 → 1

            Color top = Color.Lerp(Color.yellow, Color.white, wave);
            Color bottom = Color.Lerp(new Color(1f, 0.5f, 0f), Color.yellow, wave);
            text.colorGradient = new VertexGradient(top, top, bottom, bottom);

            // Мерцающее сияние
            float glow = Mathf.PingPong(Time.unscaledTime * 0.5f, 0.4f) + 0.6f;
            text.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, glow * 0.3f);
            text.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, Color.white);

            yield return null;
        }

        // Вернем исходный glow после удаления текста
        if (text != null)
        {
            text.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, originalGlow);
            text.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, originalGlowColor);
        }
    }
    private Sprite ПолучитьИконкуПоТипу(Тип тип)
    {
        switch (тип)
        {
            case Тип.Предмет: return иконкаПредмет;
            case Тип.Рыба: return иконкаРыба;
            case Тип.Артефакт: return иконкаАртефакт;
            case Тип.Здоровье: return иконкаЗдоровье;
          
        }

        return null;
    }
}
