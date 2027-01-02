using UnityEngine;

/// <summary>
/// Редактируемые расстояния между элементами карточки улова.
/// Добавляется на объект «Данные предмета». Все значения меняются в Inspector в Edit Mode.
/// Не меняет размеры, цвета, шрифты или иерархию самих элементов.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкаОтступовДанныхПредметаУлова : MonoBehaviour
{
    [Header("Элементы карточки")]
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform вес;
    [SerializeField] private RectTransform ртс;
    [SerializeField] private RectTransform иконка;
    [SerializeField] private RectTransform название;

    [Header("Вертикальные расстояния (единицы Canvas)")]
    [SerializeField, Min(0f)] private float отступОписаниеДоВеса = 12f;
    [SerializeField, Min(0f)] private float отступВесаДоРТС = 12f;
    [SerializeField, Min(0f)] private float отступРТСДоИконки = 12f;
    [SerializeField, Min(0f)] private float отступИконкиДоНазвания = 12f;

    private void OnEnable()
    {
        ПрименитьОтступы();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            ПрименитьОтступы();
    }

    [ContextMenu("Применить вертикальные отступы")]
    public void ПрименитьОтступы()
    {
        if (описание == null || вес == null || ртс == null || иконка == null || название == null)
            return;

        // Название остаётся опорным элементом. Остальные блоки выстраиваются над ним.
        float scale = Mathf.Max(0.0001f, transform.lossyScale.y);
        float titleTop = ВерхняяГраница(название);

        УстановитьЦентрY(иконка, titleTop + отступИконкиДоНазвания * scale + Высота(иконка) * 0.5f);
        float iconTop = ВерхняяГраница(иконка);

        УстановитьЦентрY(ртс, iconTop + отступРТСДоИконки * scale + Высота(ртс) * 0.5f);
        float rtsTop = ВерхняяГраница(ртс);

        УстановитьЦентрY(вес, rtsTop + отступВесаДоРТС * scale + Высота(вес) * 0.5f);
        float weightTop = ВерхняяГраница(вес);

        УстановитьЦентрY(описание, weightTop + отступОписаниеДоВеса * scale + Высота(описание) * 0.5f);
    }

    private static float Высота(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return corners[1].y - corners[0].y;
    }

    private static float ВерхняяГраница(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return corners[1].y;
    }

    private static void УстановитьЦентрY(RectTransform rect, float worldY)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float currentCenterY = (corners[0].y + corners[1].y) * 0.5f;
        Vector3 position = rect.position;
        position.y += worldY - currentCenterY;
        rect.position = position;
    }
}
