using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class ФормаИнвентаря : MonoBehaviour
{
    [Header("Настройки веера")]
    [Range(0f, 180f)] public float уголВеера = 45f;
    [Range(0f, 200f)] public float расстояниеМежду = 60f;
    public float радиус = 300f;
    public bool обновлятьАвто = true;
    [Header("Анимация")]
    public float скоростьАнимации = 0.4f;
    public AnimationCurve криваяРаскрытия = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private int предыдущCount = -1;
    public Coroutine текущаяАнимация;

    [Header("Активный слот")]
    public int активныйСлот = 0; // по умолчанию 0
    public float выдвижениеАктивного = 50f;

    // ----- новое поле: сохраняем активный слот при изменении набора карт -----
    public int _savedActiveSlot = -1;
    private int previousCount;
    public bool блокПереключения = false;
    public ОрганизаторИнвентаря организатор;
    public Инвентарь инвентарь;
 
 

    private void Awake() => РазложитьКарты();

    private void Start() => StartCoroutine(РазложитьКартыПослеLayout());

    private IEnumerator РазложитьКартыПослеLayout()
    {
        yield return null;
        РазложитьКарты();
    }

    private void OnValidate()
    {
        if (обновлятьАвто) РазложитьКарты();
    }

    private void OnEnable() => РазложитьКарты();

    private void Update()
    {

        if (блокПереключения == true)
        {

            return;
        }


        if (обновлятьАвто && transform.childCount != предыдущCount)
        {
            // если активный слот ещё в пределах старого диапазона — сохраняем
            if (активныйСлот >= 0 && активныйСлот < transform.childCount)
                _savedActiveSlot = активныйСлот;
            else
                _savedActiveSlot = Mathf.Clamp(активныйСлот, 0, transform.childCount - 1);

            РазложитьКарты();
        }
    }

    // вспомогательная: корректность previousCount
    private bool previousCountIsValid()
    {
        return предыдущCount > 0 && активныйСлот >= 0 && активныйСлот < предыдущCount;
      
    }

    [ContextMenu("Разложить карты")]
    public void РазложитьКарты()
    {
        if (!gameObject.activeInHierarchy)
            return; // чётко, без драмы
        if (текущаяАнимация != null)
            StopCoroutine(текущаяАнимация);
       
        // Скрываем рамки и делаем их полностью прозрачными прежде, чем начинать анимацию.
        int count = transform.childCount;
        for (int i = 0; i < count; i++)
        {
            var child = transform.GetChild(i);
            var slot = child.GetComponent<СлотИнвентаря>();
            if (slot != null && slot.рамка != null)
            {
                // сразу ставим в неактивное состояние и альфу 0
                slot.рамка.gameObject.SetActive(false);
                Color c = slot.рамка.color;
                slot.рамка.color = new Color(c.r, c.g, c.b, 0f);
            }
        }
        bool первоеРазложение = (предыдущCount < 0);
        текущаяАнимация = StartCoroutine(АнимацияВеера(!первоеРазложение ? true : false));
       
        // Включаем плавную анимацию веера (можно менять по необходимости)

    }

    public void ПроигратьАнимациюВеера(bool плавно = true)
    {
        if (!gameObject.activeInHierarchy)
            return; // чётко, без драмы
        if (текущаяАнимация != null)
            StopCoroutine(текущаяАнимация);
        текущаяАнимация = StartCoroutine(АнимацияВеера(плавно));
    }

    private IEnumerator АнимацияВеера(bool плавно)
    {
        int count = transform.childCount;
        предыдущCount = count;
        if (count == 0)
        {
            _savedActiveSlot = -1;
            yield break;
        }

        float realFanAngle = GetFanAngle(count);
        float realRadius = GetRadius(count);
        float spacingFactor = GetSpacingFactor(count);

        float startAngle = (count > 1) ? -realFanAngle / 2f : 0f;
        float angleStep = (count > 1) ? realFanAngle / (count - 1) : 0f;

        float progress = 0f;

        Vector3[] startPos = new Vector3[count];
        Quaternion[] startRot = new Quaternion[count];
        Vector3[] endPos = new Vector3[count];
        Quaternion[] endRot = new Quaternion[count];

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(
                Mathf.Sin(rad) * realRadius,
                Mathf.Cos(rad) * realRadius - realRadius,
                0f
            );
            pos.x += (i - (count - 1) / 2f) * расстояниеМежду * spacingFactor;

            endPos[i] = pos;
            endRot[i] = Quaternion.Euler(0, 0, -angle);
        }

        for (int i = 0; i < count; i++)
        {
            Transform карта = transform.GetChild(i);
            startPos[i] = карта.localPosition;
            startRot[i] = карта.localRotation;

            if (!плавно)
            {
                карта.localPosition = endPos[i];
                карта.localRotation = endRot[i];
            }

            int sortingOrder = count - 1 - i;
            Canvas canvas = карта.GetComponent<Canvas>();
            if (canvas == null) canvas = карта.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            SpriteRenderer sr = карта.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = sortingOrder;
        }

        if (!плавно)
        {
            // При первом построении веера активная карта сразу занимает
            // выбранное положение. Не запускаем вторую анимацию выдвижения.
            RestoreActiveSlotAfterLayout(false);
            yield break;
        }

        // ⚡ вот единственная правка:
        while (progress < 1f)
        {
            progress += Time.unscaledDeltaTime / скоростьАнимации; // используем unscaledDeltaTime!
            float t = криваяРаскрытия.Evaluate(Mathf.Clamp01(progress));

            for (int i = 0; i < count; i++)
            {
                Transform карта = transform.GetChild(i);
                карта.localPosition = Vector3.Lerp(startPos[i], endPos[i], t);
                карта.localRotation = Quaternion.Lerp(startRot[i], endRot[i], t);
            }

            yield return null;
        }

        for (int i = 0; i < count; i++)
        {
            Transform карта = transform.GetChild(i);
            карта.localPosition = endPos[i];
            карта.localRotation = endRot[i];
        }

        RestoreActiveSlotAfterLayout(true);
    }

    // Восстановление активного слота после layout/анимации: поднятие, слой и рамка
    private void RestoreActiveSlotAfterLayout(bool анимироватьВыдвижение = true)
    {

      

        int count = transform.childCount;


        if (count == 0)
        {
            активныйСлот = -1;
            return;
        }

        int toActivate = (_savedActiveSlot >= 0 && _savedActiveSlot < count) ? _savedActiveSlot : Mathf.Clamp(активныйСлот, 0, count - 1);
        активныйСлот = toActivate;

        for (int i = 0; i < count; i++)
        {
            Transform карта = transform.GetChild(i);

            var slots = карта.GetComponent<СлотИнвентаря>();
            if (slots.содержимое != null)
            {
                slots.ОбновитьВес();
            }
            // корректируем слои: активный поверх всех
            Canvas c = карта.GetComponent<Canvas>();
            if (c != null)
                c.sortingOrder = (i == активныйСлот) ? count : count - 1 - i;

            SpriteRenderer sr = карта.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.sortingOrder = (i == активныйСлот) ? count : count - 1 - i;

            // поднятие активного слота по Y
            Vector3 basePos = карта.localPosition;
            if (i == активныйСлот)
            {
                if (анимироватьВыдвижение)
                    StartCoroutine(ПлавноеВыдвижениеКарты(карта, basePos, выдвижениеАктивного));
                else
                    карта.localPosition = new Vector3(basePos.x, basePos.y + выдвижениеАктивного, basePos.z);
            }
            else
            {
                карта.localPosition = new Vector3(basePos.x, basePos.y, basePos.z);
            }

            // рамки: включаем только у активного, у остальных выключаем
            var slot = карта.GetComponent<СлотИнвентаря>();
            if (slot != null && slot.рамка != null)
            {
                if (i == активныйСлот)
                {
                    slot.УстановитьАктивностьРамки(true);
                    if (slot.содержимое != null)
                    {
                        slot.ОбновитьВес();
                    }
                }
                else
                {
                    // выключаем без анимации (мгновенно) — чтобы не было мигания
                    StopCoroutineIfExistsOnSlot(slot);
                    slot.рамка.gameObject.SetActive(false);
                    Color ccol = slot.рамка.color;
                    slot.рамка.color = new Color(ccol.r, ccol.g, ccol.b, 0f);
                }
            }
        }

        // очистим сохранение
        _savedActiveSlot = -1;
    }

    public void SetAllSlotsInactive()
    {
        int count = transform.childCount;
        for (int i = 0; i < count; i++)
        {
            var слот = transform.GetChild(i).GetComponent<СлотИнвентаря>();
            if (слот != null && слот.рамка != null)
            {
                слот.УстановитьАктивностьРамки(false);
                Color c = слот.рамка.color;
                слот.рамка.color = new Color(c.r, c.g, c.b, 0f);
            }
        }

        активныйСлот = -1; // активного нет до удаления/уменьшения
    }

    private IEnumerator ПлавноеВыдвижениеКарты(Transform карта, Vector3 basePos, float выдвижение)
    {
     
        float t = 0f;
        float длительность = скоростьАнимации * 0.7f; // чуть быстрее, чем общая анимация
        float startY = карта.localPosition.y;
        float targetY = basePos.y + выдвижение;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / длительность;
            float smooth = криваяРаскрытия.Evaluate(t);
            карта.localPosition = new Vector3(basePos.x, Mathf.Lerp(startY, targetY, smooth), basePos.z);
            yield return null;
        }

        карта.localPosition = new Vector3(basePos.x, targetY, basePos.z);
    }
    // Останавливаем корутину рамки, если она где-то еще запущена (обходной путь)
    private void StopCoroutineIfExistsOnSlot(СлотИнвентаря slot)
    {
        // если у тебя внутри СлотИнвентаря анимация - она хранится в private поле,
        // мы не можем её напрямую остановить — но мы заранее в СлотИнвентаря реализовали StopCoroutine по тому же экземпляру.
        // Здесь оставляем заглушку — если нужно, можно добавить публичный метод CancelFrameAnimation() в СлотИнвентаря.
    }

    // 📏 Гибкий угол веера
    private float GetFanAngle(int count)
    {
        if (count <= 1) return 0f;
        if (count == 2) return 50f;
        if (count == 3) return 50f;
        if (count == 4) return 50f;
        if (count <= 6) return 50f;
        if (count <= 10) return 60f;
        if (count <= 15) return 80f;
        return 100f;
    }

    private float GetRadius(int count)
    {
        if (count <= 2) return радиус * 0.6f;
        if (count <= 4) return радиус * 0.8f;
        if (count <= 6) return радиус * 0.9f;
        if (count <= 10) return радиус;
        if (count <= 15) return радиус * 1.1f;
        return радиус * 1.25f;
    }

    private float GetSpacingFactor(int count)
    {
        if (count <= 2) return 0.6f;
        if (count <= 4) return 0.7f;
        if (count <= 6) return 0.8f;
        if (count <= 10) return 1f;
        if (count <= 15) return 1.1f;
        return 1.2f;
    }

    public IEnumerator ПереключитьСлот(int старый, int новый, float выдвижение)
    {
     
        int count = transform.childCount;
        if (count == 0) yield break;

        старый = Mathf.Clamp(старый, 0, count - 1);
        новый = Mathf.Clamp(новый, 0, count - 1);

        // Повторный выбор уже активной карты не должен запускать анимацию.
        if (старый == новый)
        {
            активныйСлот = новый;
            yield break;
        }

        ЗвуковойЭфект.Instance?.ПроигратьЗвук2Д("ВыборКарты");
        активныйСлот = новый;
        // Сохраняем стартовые позиции всех карт
        Vector3[] startPos = new Vector3[count];
        Quaternion[] startRot = new Quaternion[count];
        for (int i = 0; i < count; i++)
        {
            Transform карта = transform.GetChild(i);
            startPos[i] = карта.localPosition;
            startRot[i] = карта.localRotation;
        }

        // Получаем ссылки на слоты один раз (убрал получение внутри цикла)
        var старыйСлот = (старый >= 0 && старый < count) ? transform.GetChild(старый).GetComponent<СлотИнвентаря>() : null;
        var новыйСлот = (новый >= 0 && новый < count) ? transform.GetChild(новый).GetComponent<СлотИнвентаря>() : null;

        if (старыйСлот) старыйСлот.УстановитьАктивностьРамки(false);
        if (новыйСлот) новыйСлот.УстановитьАктивностьРамки(true);

        // Вычисляем целевые позиции с учётом нового активного
        Vector3[] targetPos = new Vector3[count];
        Quaternion[] targetRot = new Quaternion[count];

        float fanAngle = GetFanAngle(count);
        float radius = GetRadius(count);
        float spacing = GetSpacingFactor(count);

        float startAngle = (count > 1) ? -fanAngle / 2f : 0f;
        float angleStep = (count > 1) ? fanAngle / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            float rad = angle * Mathf.Deg2Rad;

            Vector3 pos = new Vector3(
                Mathf.Sin(rad) * radius,
                Mathf.Cos(rad) * radius - radius,
                0f
            );
            pos.x += (i - (count - 1) / 2f) * расстояниеМежду * spacing;

            // Поднимаем новый активный слот
            if (i == новый)
                pos.y += выдвижение;

            targetPos[i] = pos;
            targetRot[i] = Quaternion.Euler(0, 0, -angle);
        }

        // Обновляем слои заранее, чтобы активный был поверх
        for (int i = 0; i < count; i++)
        {
            Canvas c = transform.GetChild(i).GetComponent<Canvas>();
            if (c != null)
                c.sortingOrder = (i == новый) ? count : count - 1 - i;

            SpriteRenderer sr = transform.GetChild(i).GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.sortingOrder = (i == новый) ? count : count - 1 - i;
        }

        float t = 0f;
        float duration = скоростьАнимации;

        // Плавная интерполяция всех карт одновременно
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            float smooth = криваяРаскрытия.Evaluate(t);

            for (int i = 0; i < count; i++)
            {
                Transform карта = transform.GetChild(i);
                карта.localPosition = Vector3.Lerp(startPos[i], targetPos[i], smooth);
                карта.localRotation = Quaternion.Lerp(startRot[i], targetRot[i], smooth);
            }

            yield return null;
        }

        // Финальные позиции на случай, если осталась маленькая погрешность
        for (int i = 0; i < count; i++)
        {
            Transform карта = transform.GetChild(i);
            карта.localPosition = targetPos[i];
            карта.localRotation = targetRot[i];
        }

        // Обновляем поле активного слота
       
    }


    public void УдалитьСлот(int индекс)
    {
        if (индекс < 0 || индекс >= transform.childCount)
            return;

        Transform удаляемаяКарта = transform.GetChild(индекс);
        // Отсоединяем удаляемую карту, чтобы она не участвовала в новом веере.
        удаляемаяКарта.SetParent(transform.parent, true);

        LayoutElement layout = удаляемаяКарта.GetComponent<LayoutElement>();
        if (layout == null)
            layout = удаляемаяКарта.gameObject.AddComponent<LayoutElement>();
        layout.ignoreLayout = true;

        CanvasGroup canvasGroup = удаляемаяКарта.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = удаляемаяКарта.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        Vector3 scale = удаляемаяКарта.localScale;
        StartCoroutine(АнимацияУдаленияКарты(удаляемаяКарта, canvasGroup, scale));

        if (transform.childCount == 0)
        {
            активныйСлот = 0;
            _savedActiveSlot = -1;
        }
        else
        {
            активныйСлот = Mathf.Clamp(активныйСлот, 0, transform.childCount - 1);
            _savedActiveSlot = активныйСлот;
            РазложитьКарты();
        }

        if (инвентарь != null)
            инвентарь.ВызватьОбновление();
    }

    private IEnumerator АнимацияУдаленияКарты(
        Transform карта,
        CanvasGroup canvasGroup,
        Vector3 исходныйМасштаб)
    {
        const float длительность = 0.22f;
        float время = 0f;

        while (время < 1f && карта != null)
        {
            время += Time.unscaledDeltaTime / длительность;
            float t = Mathf.Clamp01(время);
            canvasGroup.alpha = 1f - t;
            карта.localScale = Vector3.Lerp(
                исходныйМасштаб,
                исходныйМасштаб * 0.72f,
                t);
            yield return null;
        }

        if (карта != null)
            Destroy(карта.gameObject);
    }

    public IEnumerator АнимацияАктивацииКарты(int индексСлота, ЭлементИнвентаря элемент)
    {
        if (элемент == null || индексСлота < 0 || индексСлота >= transform.childCount)
            yield break;

        блокПереключения = true;

        Transform исходныйСлот = transform.GetChild(индексСлота);
        var uiSlot = исходныйСлот.GetComponent<СлотИнвентаря>();
        GameObject картаДляАнимации = null;
        bool этоКлон = элемент.количество > 1;
        bool нужноУдалитьЭлемент = !этоКлон;

        try
        {
            if (ЗвуковойЭфект.Instance != null)
                ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("ВытащитьКарту");

            if (uiSlot != null && uiSlot.рамка != null)
                uiSlot.рамка.gameObject.SetActive(false);

            if (этоКлон)
            {
                // Сначала списываем одну единицу из стека и сразу обновляем исходную карту.
                элемент.количество = Mathf.Max(0, элемент.количество - 1);
                if (uiSlot != null)
                    uiSlot.Установить(элемент);

                if (организатор != null && организатор.инвентарь != null)
                    организатор.инвентарь.ОбновитьUI();

                // Для анимации создаём отдельную карту с одной единицей.
                картаДляАнимации = Instantiate(исходныйСлот.gameObject, transform.parent);
                var клонСлот = картаДляАнимации.GetComponent<СлотИнвентаря>();
                if (клонСлот != null)
                {
                    клонСлот.Установить(new ЭлементИнвентаря(элемент.предмет, 1));
                    if (клонСлот.рамка != null)
                        клонСлот.рамка.gameObject.SetActive(false);
                }

                картаДляАнимации.transform.position = исходныйСлот.position;
                картаДляАнимации.transform.rotation = исходныйСлот.rotation;
            }
            else
            {
                // Последняя единица: анимируется и затем удаляется сама карта из руки.
                картаДляАнимации = исходныйСлот.gameObject;
                картаДляАнимации.transform.SetParent(transform.parent, true);

                var layout = картаДляАнимации.GetComponent<LayoutElement>();
                if (layout != null)
                    Destroy(layout);

                картаДляАнимации.transform.position = исходныйСлот.position;
                картаДляАнимации.transform.rotation = Quaternion.identity;
            }

            RectTransform rt = картаДляАнимации.GetComponent<RectTransform>();
            if (rt != null)
            {
                Vector3 старт = rt.anchoredPosition;
                Vector3 центр = rt.parent.InverseTransformPoint(
                    new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));

                float t = 0f;
                const float скорость = 2.5f;

                while (t < 1f)
                {
                    t += Time.unscaledDeltaTime * скорость;
                    float smooth = Mathf.SmoothStep(0f, 1f, t);
                    rt.anchoredPosition = Vector3.Lerp(старт, центр, smooth);
                    картаДляАнимации.transform.rotation =
                        Quaternion.Lerp(исходныйСлот.rotation, Quaternion.identity, smooth);
                    yield return null;
                }

                rt.anchoredPosition = центр;
            }

            // Развал — дополнительный эффект. Если компонент не настроен, удаление
            // всё равно должно завершиться, а не оставлять карту в центре экрана.
            var разбиваемая = картаДляАнимации.GetComponent<РазбиваемаяКарта>();
            if (разбиваемая != null)
                yield return StartCoroutine(разбиваемая.АнимацияРазвала());
        }
        finally
        {
            // Очистка выполняется и после штатного завершения анимации, и при
            // досрочном прерывании/ошибке внутри дополнительного эффекта.
            if (картаДляАнимации != null)
                Destroy(картаДляАнимации);

            if (нужноУдалитьЭлемент && организатор != null &&
                организатор.инвентарь != null && организатор.инвентарь.элементы != null)
            {
                int фактическийИндекс = организатор.инвентарь.элементы.IndexOf(элемент);
                if (фактическийИндекс >= 0)
                    организатор.инвентарь.элементы.RemoveAt(фактическийИндекс);
            }

            if (организатор != null && организатор.инвентарь != null)
                организатор.инвентарь.ОбновитьUI();

            блокПереключения = false;

            if (transform.childCount == 0)
            {
                активныйСлот = -1;
                _savedActiveSlot = -1;
            }
            else
            {
                _savedActiveSlot = Mathf.Clamp(индексСлота, 0, transform.childCount - 1);
                РазложитьКарты();
            }

            if (инвентарь != null)
                инвентарь.ВызватьОбновление();
        }
    }


}