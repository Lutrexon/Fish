using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

public class ЭффектыКнопкиРазмер : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Цель масштабирования")]
    public Transform цельДляМасштабирования;

    [Header("Анимация наведения")]
    [Tooltip("Масштаб наведения. Значения меньше 1 трактуются как прежняя настройка силы эффекта и преобразуются в увеличение.")]
    public Vector3 масштабПриНаведении = new Vector3(1.2f, 1.2f, 1f);
    public float времяАнимации = 0.2f;

    [Tooltip("Для UI масштабирование всегда равномерное и относительно исходного размера.")]
    public bool равномерноеМасштабированиеUI = true;

    private Vector3 исходныйРазмер;
    private Vector2 исходнаяПозиция;
    private RectTransform цельRect;
    private Coroutine анимация;
    private Vector3 центрВизуальныхЭлементов;
    private bool позицияУправляетсяLayoutGroup;

    private void Awake()
    {
        if (цельДляМасштабирования == null)
            цельДляМасштабирования = transform;

        if (цельДляМасштабирования == null)
            return;

        исходныйРазмер = цельДляМасштабирования.localScale;
        цельRect = цельДляМасштабирования as RectTransform;

        if (цельRect != null)
        {
            исходнаяПозиция = цельRect.anchoredPosition;
            позицияУправляетсяLayoutGroup = цельRect.parent != null &&
                цельRect.parent.GetComponent<LayoutGroup>() != null;
        }
    }

    private void OnEnable()
    {
        ВосстановитьИсходноеПоложение();
    }

    private void OnDisable()
    {
        if (анимация != null)
        {
            StopCoroutine(анимация);
            анимация = null;
        }

        ВосстановитьИсходноеПоложение();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (анимация == null)
            ОбновитьИсходноеСостояниеПередНаведением();

        ЗапуститьАнимацию(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ЗапуститьАнимацию(false);
    }

    private void ЗапуститьАнимацию(bool наведение)
    {
        if (цельДляМасштабирования == null)
            return;

        if (анимация != null)
            StopCoroutine(анимация);

        анимация = StartCoroutine(АнимироватьРазмер(наведение));
    }

    private Vector3 ПолучитьМасштабНаведения()
    {
        if (цельRect == null || !равномерноеМасштабированиеUI)
            return Vector3.Scale(исходныйРазмер, масштабПриНаведении);

        float заданныйX = Mathf.Abs(масштабПриНаведении.x);
        float заданныйY = Mathf.Abs(масштабПриНаведении.y);
        float коэффициент;

        if (Mathf.Max(заданныйX, заданныйY) > 2f)
        {
            // В старых сценах часть значений записана как абсолютный Scale
            // (например, 9 / 12), а не как множитель. Сравниваем их с
            // фактическим исходным Scale этой кнопки.
            float отношениеX = заданныйX / Mathf.Max(Mathf.Abs(исходныйРазмер.x), 0.0001f);
            float отношениеY = заданныйY / Mathf.Max(Mathf.Abs(исходныйРазмер.y), 0.0001f);
            коэффициент = Mathf.Max(отношениеX, отношениеY);
        }
        else
        {
            // Значения меньше единицы из старых настроек трактуем как
            // интенсивность эффекта, а не как команду сжать кнопку.
            float множительX = заданныйX < 1f ? 2f - заданныйX : заданныйX;
            float множительY = заданныйY < 1f ? 2f - заданныйY : заданныйY;
            коэффициент = Mathf.Max(множительX, множительY);
        }

        // Старые некорректные значения не должны превращать кнопку
        // в огромный объект. Увеличение остаётся умеренным и равномерным.
        коэффициент = Mathf.Clamp(коэффициент, 1.05f, 1.2f);
        return исходныйРазмер * коэффициент;
    }

    private IEnumerator АнимироватьРазмер(bool наведение)
    {
        Vector3 старт = цельДляМасштабирования.localScale;
        Vector3 цель = наведение ? ПолучитьМасштабНаведения() : исходныйРазмер;
        float длительность = Mathf.Max(0.01f, времяАнимации);
        float время = 0f;

        while (время < длительность)
        {
            float t = Mathf.Clamp01(время / длительность);
            Vector3 размер = Vector3.Lerp(старт, цель, t);
            цельДляМасштабирования.localScale = размер;
            ОбновитьПоложениеДляМасштабированияОтЦентра(размер);

            время += Time.unscaledDeltaTime;
            yield return null;
        }

        цельДляМасштабирования.localScale = цель;
        ОбновитьПоложениеДляМасштабированияОтЦентра(цель);

        if (!наведение)
            ВосстановитьИсходноеПоложение();

        анимация = null;
    }

    private void ОбновитьИсходноеСостояниеПередНаведением()
    {
        if (цельДляМасштабирования == null)
            return;

        исходныйРазмер = цельДляМасштабирования.localScale;
        if (цельRect != null)
        {
            исходнаяПозиция = цельRect.anchoredPosition;
            Canvas.ForceUpdateCanvases();
            центрВизуальныхЭлементов = ПолучитьЦентрВизуальныхЭлементов();
        }
    }

    private Vector3 ПолучитьЦентрВизуальныхЭлементов()
    {
        if (цельRect == null)
            return Vector3.zero;

        RectTransform[] элементы = цельRect.GetComponentsInChildren<RectTransform>(true);
        Vector3 минимум = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 максимум = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        Vector3[] углы = new Vector3[4];
        bool найдено = false;

        foreach (RectTransform элемент in элементы)
        {
            if (элемент == null || элемент.rect.width <= 0f || элемент.rect.height <= 0f)
                continue;

            элемент.GetWorldCorners(углы);
            for (int i = 0; i < углы.Length; i++)
            {
                Vector3 локальнаяТочка = цельRect.InverseTransformPoint(углы[i]);
                минимум = Vector3.Min(минимум, локальнаяТочка);
                максимум = Vector3.Max(максимум, локальнаяТочка);
                найдено = true;
            }
        }

        return найдено ? (минимум + максимум) * 0.5f : Vector3.zero;
    }

    private void ОбновитьПоложениеДляМасштабированияОтЦентра(Vector3 текущийРазмер)
    {
        if (цельRect == null || позицияУправляетсяLayoutGroup)
            return;

        // Некоторые кнопки главного меню имеют пустой RectTransform,
        // а видимые фон и текст находятся в дочерних объектах.
        // Центрируем масштаб по реальным границам всей видимой группы,
        // а не по пустому RectTransform родителя.
        Vector3 разницаМасштаба = исходныйРазмер - текущийРазмер;
        Vector3 локальноеСмещение = Vector3.Scale(центрВизуальныхЭлементов, разницаМасштаба);
        Vector3 смещениеРодителя = цельRect.localRotation * локальноеСмещение;

        цельRect.anchoredPosition = исходнаяПозиция +
            new Vector2(смещениеРодителя.x, смещениеРодителя.y);
    }

    private void ВосстановитьИсходноеПоложение()
    {
        if (цельДляМасштабирования != null)
            цельДляМасштабирования.localScale = исходныйРазмер;

        // LayoutGroup сам размещает дочерние кнопки. Запись anchoredPosition
        // поверх его расчётов вызывала краткий скачок кнопок в сторону.
        if (цельRect != null && !позицияУправляетсяLayoutGroup)
            цельRect.anchoredPosition = исходнаяПозиция;
    }
}