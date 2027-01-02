using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Управляет только размерами окон названия и описания предмета.
/// Не меняет график, цвета, позиции и компоновку остальных элементов карточки.
/// Золотая рамка является внешним слоем, тёмная панель расположена внутри неё.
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
    [SerializeField] private Vector2 размерНазвание = new Vector2(360f, 48f);
    [SerializeField, Min(1f)] private float минимальнаяШиринаНазвания = 240f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаНазвания = 420f;
    [SerializeField, Min(0f)] private float горизонтальныеОтступыНазвания = 38f;

    [Header("Окно описания")]
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform описаниеПанель;
    [SerializeField] private RectTransform описаниеРамка;
    [SerializeField] private Vector2 размерОписание = new Vector2(360f, 70f);

    [Header("Толщина рамки")]
    [SerializeField, Range(2f, 4f)] private float выступРамки = 3f;

    private string последнийТекстНазвания;

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ПрименитьРазмерыОкон();
    }

    private void LateUpdate()
    {
        if (Application.isPlaying)
            return;

        if (текстНазвания != null && текстНазвания.text != последнийТекстНазвания)
            ПрименитьРазмерыОкон();
    }

    [ContextMenu("Применить размеры окон названия и описания")]
    public void ПрименитьРазмерыОкон()
    {
        if (Application.isPlaying)
            return;

        ОбновитьРазмерНазвания();

        if (описание != null)
            описание.sizeDelta = размерОписание;

        НастроитьСлои(название, названиеРамка, названиеПанель, "названия");
        НастроитьСлои(описание, описаниеРамка, описаниеПанель, "описания");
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

        название.sizeDelta = new Vector2(width, размерНазвание.y);
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
    }

    private void НастроитьСлои(RectTransform окно, RectTransform рамка,
        RectTransform панель, string подпись)
    {
        if (окно == null || рамка == null || панель == null)
            return;

        // Сохраняем существующие объекты и компоненты, меняем только родительскую связь двух слоёв.
        if (рамка.parent != окно)
            рамка.SetParent(окно, false);

        if (панель.parent != рамка)
            панель.SetParent(рамка, false);

        рамка.SetAsFirstSibling();
        RectTransform рамкаRect = рамка;
        рамкаRect.anchorMin = Vector2.zero;
        рамкаRect.anchorMax = Vector2.one;
        рамкаRect.pivot = new Vector2(0.5f, 0.5f);
        рамкаRect.offsetMin = Vector2.zero;
        рамкаRect.offsetMax = Vector2.zero;
        рамкаRect.localScale = Vector3.one;
        рамкаRect.localRotation = Quaternion.identity;
        рамкаRect.anchoredPosition3D = Vector3.zero;

        RectTransform панельRect = панель;
        панельRect.anchorMin = Vector2.zero;
        панельRect.anchorMax = Vector2.one;
        панельRect.pivot = new Vector2(0.5f, 0.5f);
        панельRect.offsetMin = new Vector2(выступРамки, выступРамки);
        панельRect.offsetMax = new Vector2(-выступРамки, -выступРамки);
        панельRect.localScale = Vector3.one;
        панельRect.localRotation = Quaternion.identity;
        панельRect.anchoredPosition3D = Vector3.zero;

        Image image = рамка.GetComponent<Image>();
        if (image != null && image.sprite != null)
        {
            if (image.sprite.border.sqrMagnitude > 0f)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }
            else
                Debug.LogWarning($"У рамки {рамка.name} спрайт не содержит 9-slice Borders. Проверьте Sprite Editor.", рамка);
        }
    }
}
