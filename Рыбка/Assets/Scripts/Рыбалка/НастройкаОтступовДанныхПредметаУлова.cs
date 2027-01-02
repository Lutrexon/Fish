using UnityEngine;
using TMPro;

/// <summary>
/// Пять независимых вертикальных отступов от нижней границы заголовка «Ваш улов»
/// до верхней границы каждого элемента карточки.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкаОтступовДанныхПредметаУлова : MonoBehaviour
{
    [Header("Опорный заголовок")]
    [SerializeField] private RectTransform вашУлов;

    [Header("Элементы карточки")]
    [SerializeField] private RectTransform название;
    [SerializeField] private RectTransform иконка;
    [SerializeField] private RectTransform ртс;
    [SerializeField] private RectTransform вес;
    [SerializeField] private RectTransform описание;

    [Header("Отступы от нижней границы «Ваш улов» до верхней границы элемента")]
    [SerializeField, Min(0f)] private float отступДоНазвания = 24f;
    [SerializeField, Min(0f)] private float отступДоИконки = 104f;
    [SerializeField, Min(0f)] private float отступДоРТС = 184f;
    [SerializeField, Min(0f)] private float отступДоВеса = 248f;
    [SerializeField, Min(0f)] private float отступДоОписания = 312f;

    private void OnEnable()
    {
        НайтиОпорныйЗаголовок();
        ПрименитьОтступы();
    }

    private void OnValidate()
    {
        // Изменения из Inspector применяет специальный Editor с Undo.RecordObjects.
        // Здесь намеренно не двигаем RectTransform: OnValidate без Undo ломал Ctrl+Z.
    }

    [ContextMenu("Применить пять отступов от «Ваш улов»")]
    public void ПрименитьОтступы()
    {
        НайтиОпорныйЗаголовок();
        if (вашУлов == null)
            return;

        float scale = Mathf.Max(0.0001f, вашУлов.lossyScale.y);
        float baseline = НижняяГраница(вашУлов);

        УстановитьВерхнююГраницу(название, baseline - отступДоНазвания * scale);
        УстановитьВерхнююГраницу(иконка, baseline - отступДоИконки * scale);
        УстановитьВерхнююГраницу(ртс, baseline - отступДоРТС * scale);
        УстановитьВерхнююГраницу(вес, baseline - отступДоВеса * scale);
        УстановитьВерхнююГраницу(описание, baseline - отступДоОписания * scale);
    }

    private void НайтиОпорныйЗаголовок()
    {
        if (вашУлов != null)
            return;

        RectTransform[] all = transform.root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in all)
        {
            // В сцене заголовок называется «Ваш улов надпись ...», а TMP-текст
            // локализуется и содержит двоеточие («Ваш улов:»).
            if (rect.name.StartsWith("Ваш улов надпись", System.StringComparison.OrdinalIgnoreCase))
            {
                вашУлов = rect;
                return;
            }

            TMP_Text text = rect.GetComponent<TMP_Text>();
            if (text != null && !string.IsNullOrWhiteSpace(text.text) &&
                text.text.Trim().StartsWith("Ваш улов", System.StringComparison.OrdinalIgnoreCase))
            {
                вашУлов = rect;
                return;
            }
        }
    }

    private static float НижняяГраница(RectTransform rect)
    {
        if (rect == null)
            return 0f;

        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float minY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            minY = Mathf.Min(minY, corners[i].y);
        return minY;
    }

    private static void УстановитьВерхнююГраницу(RectTransform rect, float targetWorldY)
    {
        if (rect == null)
            return;

        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float maxY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            maxY = Mathf.Max(maxY, corners[i].y);

        Vector3 position = rect.position;
        position.y += targetWorldY - maxY;
        rect.position = position;
    }
}
