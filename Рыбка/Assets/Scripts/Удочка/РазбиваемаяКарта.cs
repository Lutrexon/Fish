using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class РазбиваемаяКарта : MonoBehaviour
{
    [Header("Куски по редкости")]
    public Sprite[] кускиОбычный;
    public Sprite[] кускиРедкий;
    public Sprite[] кускиЭпический;
    public Sprite[] кускиЛегендарный;

    [HideInInspector] public Sprite[] кускиСпрайтов;

    public Image[] изображения;
    public Image отдельныйКусок;
    public Image главныйКусок; // новый Image для плавного появления
    public Canvas канвас;
    public float скорость = 1.8f;
    public float разлет = 120f;
    public float fadeSpeed = 2f;
    public float силаТряски = 40f;
    public float масштабКусков = 2f;
    public int sortingOrderКусков = 100;

    public TextMeshProUGUI текстЦены;
    public TextMeshProUGUI текстВесов;
    public TextMeshProUGUI текстПрочности;


    private СлотИнвентаря слот;

    void Awake()
    {
        if (канвас == null)
        {
            GameObject go = GameObject.Find("CanvasГлавный");
            if (go != null)
                канвас = go.GetComponent<Canvas>();
            else
                Debug.LogError("Canvas с именем 'CanvasГлавный' не найден на сцене!");
        }

        слот = GetComponent<СлотИнвентаря>();
       
    }
    void ОбновитьКусочкиПоРедкости()
    {

        if (слот != null && слот.содержимое != null)
        {
            switch (слот.содержимое.предмет.редкость)
            {
                case Редкость.Обычный: кускиСпрайтов = кускиОбычный; break;
                case Редкость.Редкий: кускиСпрайтов = кускиРедкий; break;
                case Редкость.Эпический: кускиСпрайтов = кускиЭпический; break;
                case Редкость.Легендарный: кускиСпрайтов = кускиЛегендарный; break;
            }
        }
    }




    public IEnumerator АнимацияРазвала()
    {
        текстВесов.gameObject.SetActive(false);
        текстЦены.gameObject.SetActive(false);
        текстПрочности.gameObject.SetActive(false);
        ОбновитьКусочкиПоРедкости();
        // --- 1. Тряска отдельного куска ---
        float shakeTime = 0.5f;
        float tShake = 0f;

        // Устанавливаем главный кусок почти прозрачным
        if (главныйКусок != null)
            главныйКусок.color = new Color(1, 1, 1, 0f);

        while (tShake < shakeTime)
        {
            tShake += Time.unscaledDeltaTime;
            RectTransform rt = отдельныйКусок.rectTransform;
            Vector2 старт = rt.anchoredPosition;   // ← сохраняем изначальную позицию ДО цикла

            while (tShake < shakeTime)
            {
                tShake += Time.unscaledDeltaTime;

                if (отдельныйКусок != null)
                {
                    Vector2 shake = Random.insideUnitCircle * силаТряски;
                    rt.anchoredPosition = старт + shake;  // ← shake поверх оригинала, не копится
                }

                // плавное появление главного куска
                if (главныйКусок != null)
                {
                    float targetAlpha = 1f;
                    Color c = главныйКусок.color;
                    c.a = Mathf.Lerp(c.a, targetAlpha, Time.unscaledDeltaTime * 5f);
                    главныйКусок.color = c;
                }

                yield return null;
            }

            // 🔥 после тряски возвращаем на исходное место
            rt.anchoredPosition = старт;

            // плавное появление главного куска до alpha = 0.8
            if (главныйКусок != null)
            {
                float targetAlpha = 1f;
                Color c = главныйКусок.color;
                c.a = Mathf.Lerp(c.a, targetAlpha, Time.unscaledDeltaTime * 5f);
                главныйКусок.color = c;
            }

            yield return null;
        }

        
        // --- 2. Резко делаем прозрачными все изображения ---
        foreach (var img in изображения)
        {
            if (img != null)
                img.color = new Color(1, 1, 1, 0f);
        }

        // --- 3. Создаём куски и разлетаем ---
        int n = кускиСпрайтов.Length;
        Image[] spawned = new Image[n];
        Vector2[] направления = new Vector2[n];
        float[] скоростиКусков = new float[n];

        for (int i = 0; i < n; i++)
        {
            GameObject go = new GameObject("Кусок_" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(канвас.transform, false);

            Image img = go.GetComponent<Image>();
            img.sprite = кускиСпрайтов[i];
            img.SetNativeSize();
            img.rectTransform.localScale = Vector3.one * масштабКусков;

            Canvas canvasComp = go.AddComponent<Canvas>();
            canvasComp.overrideSorting = true;

            canvasComp.sortingOrder = (i >= n - 4) ? sortingOrderКусков + 10 : sortingOrderКусков;

            img.rectTransform.position = transform.position;
            spawned[i] = img;

            // направления
            if (i == 0) направления[i] = new Vector2(-1, -1).normalized;
            else if (i == 1) направления[i] = new Vector2(1, -1).normalized;
            else if (i == 2) направления[i] = new Vector2(-1, 1).normalized;
            else if (i == 3) направления[i] = new Vector2(1, 1).normalized;
            else if (i == 4) направления[i] = new Vector2(-0.5f, -1).normalized;
            else if (i == 5) направления[i] = new Vector2(0.5f, -1).normalized;
            else if (i == 6) направления[i] = new Vector2(0.5f, 1).normalized;
            else if (i == 7) направления[i] = new Vector2(-0.5f, 1).normalized;
            else
            {
                float angle = i * (360f / n);
                направления[i] = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            }

            скоростиКусков[i] = Random.Range(разлет * 0.5f, разлет);
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime * скорость;
            for (int i = 0; i < n; i++)
            {
                spawned[i].rectTransform.anchoredPosition += направления[i] * скоростиКусков[i] * Time.unscaledDeltaTime;
                spawned[i].color = new Color(1, 1, 1, 1f - t * fadeSpeed);
            }
            yield return null;
        }

        foreach (var img in spawned)
            Destroy(img.gameObject);
    }
}
