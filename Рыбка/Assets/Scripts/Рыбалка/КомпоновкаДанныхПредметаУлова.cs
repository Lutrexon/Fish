using UnityEngine;
using TMPro;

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
    [SerializeField] private TMP_Text текстНазвания;
    [SerializeField] private Vector2 размерНазвание = new Vector2(360f, 58f);
    [SerializeField, Min(1f)] private float минимальнаяШиринаНазвания = 270f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаНазвания = 472f;
    [SerializeField, Min(0f)] private float горизонтальныеОтступыНазвания = 38f;

    [Header("Окно описания")]
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform описаниеПанель;
    [SerializeField] private RectTransform описаниеРамка;
    [SerializeField] private Vector2 размерОписание = new Vector2(382f, 82f);

    [Header("Рамки")]
    [SerializeField, Min(0f)] private float выступРамки = 3f;

    private Vector2 последнийРазмерПанелиНазвания;
    private Vector2 последнийРазмерПанелиОписания;
    private string последнийТекстНазвания;

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ПрименитьРазмерыОкон();
    }

    private void LateUpdate()
    {
        // Ширина названия меняется по содержимому, но только в пределах заданного диапазона.
        if (текстНазвания != null && текстНазвания.text != последнийТекстНазвания)
            ОбновитьРазмерНазвания();

        // В том числе поддерживает анимируемую высоту описания.
        СинхронизироватьРамки();
    }

    [ContextMenu("Применить размеры окон названия и описания")]
    public void ПрименитьРазмерыОкон()
    {
        if (Application.isPlaying)
            return;

        ОбновитьРазмерНазвания();

        if (описание != null)
            описание.sizeDelta = размерОписание;

        if (описаниеПанель != null)
            описаниеПанель.sizeDelta = размерОписание - Vector2.one * (выступРамки * 2f);

        СинхронизироватьРамки();
    }

    private void ОбновитьРазмерНазвания()
    {
        if (название == null)
            return;

        float width = размерНазвание.x;
        if (текстНазвания != null && !string.IsNullOrEmpty(текстНазвания.text))
        {
            float preferredWidth = текстНазвания.GetPreferredValues(текстНазвания.text).x;
            width = Mathf.Clamp(preferredWidth + горизонтальныеОтступыНазвания,
                минимальнаяШиринаНазвания, максимальнаяШиринаНазвания);
        }

        Vector2 size = new Vector2(width, размерНазвание.y);
        название.sizeDelta = size;

        if (названиеПанель != null)
            названиеПанель.sizeDelta = size - Vector2.one * (выступРамки * 2f);

        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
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

}
