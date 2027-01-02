using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Управляет только размерами окон названия и описания предмета.
/// Остальные элементы карточки, их позиции, цвета и компоновку не изменяет.
/// Рамки синхронизируются с размером соответствующих панелей.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class КомпоновкаДанныхПредметаУлова : MonoBehaviour
{
    [Header("Окно названия")]
    [SerializeField] private RectTransform название;
    [SerializeField] private RectTransform названиеПанель;
    [SerializeField] private RectTransform названиеРамка;
    [SerializeField] private Vector2 размерНазвание = new Vector2(360f, 56f);

    [Header("Окно описания")]
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform описаниеПанель;
    [SerializeField] private RectTransform описаниеРамка;
    [SerializeField] private Vector2 размерОписание = new Vector2(382f, 76f);

    [Header("Рамки")]
    [SerializeField, Min(0f)] private float выступРамки = 3f;

    private Vector2 последнийРазмерПанелиНазвания;
    private Vector2 последнийРазмерПанелиОписания;

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ПрименитьРазмерыОкон();
    }

    private void LateUpdate()
    {
        // В том числе поддерживает анимируемую высоту описания.
        СинхронизироватьРамки();
    }

    [ContextMenu("Применить размеры окон названия и описания")]
    public void ПрименитьРазмерыОкон()
    {
        if (Application.isPlaying)
            return;

        if (название != null)
            название.sizeDelta = размерНазвание;

        if (названиеПанель != null)
            названиеПанель.sizeDelta = размерНазвание - Vector2.one * (выступРамки * 2f);

        if (описание != null)
            описание.sizeDelta = размерОписание;

        if (описаниеПанель != null)
            описаниеПанель.sizeDelta = размерОписание - Vector2.one * (выступРамки * 2f);

        ПодготовитьРамкуДляLayout(названиеРамка);
        ПодготовитьРамкуДляLayout(описаниеРамка);
        СинхронизироватьРамки();
    }

    private void СинхронизироватьРамки()
    {
        СинхронизироватьРамку(названиеПанель, названиеРамка, ref последнийРазмерПанелиНазвания);
        СинхронизироватьРамку(описаниеПанель, описаниеРамка, ref последнийРазмерПанелиОписания);
    }

    private void СинхронизироватьРамку(RectTransform panel, RectTransform frame, ref Vector2 lastSize)
    {
        if (panel == null || frame == null)
            return;

        Vector2 panelSize = panel.rect.size;
        if ((panelSize - lastSize).sqrMagnitude < 0.01f &&
            frame.anchoredPosition == panel.anchoredPosition)
            return;

        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        frame.pivot = new Vector2(0.5f, 0.5f);
        frame.anchoredPosition = panel.anchoredPosition;

        float scale = Mathf.Max(0.001f, Mathf.Abs(frame.localScale.x));
        frame.sizeDelta = (panelSize + Vector2.one * (выступРамки * 2f)) / scale;

        lastSize = panelSize;
    }

    private static void ПодготовитьРамкуДляLayout(RectTransform frame)
    {
        if (frame == null || Application.isPlaying)
            return;

        LayoutElement element = frame.GetComponent<LayoutElement>();
        if (element == null)
            element = frame.gameObject.AddComponent<LayoutElement>();

        element.ignoreLayout = true;
    }
}
