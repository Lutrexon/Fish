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
    [SerializeField] private float отступОписаниеДоВеса = 12f;
    [SerializeField] private float отступВесаДоРТС = 12f;
    [SerializeField] private float отступРТСДоИконки = 12f;
    [SerializeField] private float отступИконкиДоНазвания = 12f;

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

        // Название — нижняя опорная точка. Положительные значения оставляют зазор,
        // отрицательные сближают блоки и позволяют менять их взаимное положение.
        float scale = Mathf.Max(0.0001f, transform.lossyScale.y);
        float titleTop = ВерхняяГраница(название);

        УстановитьНижнююГраницу(иконка, titleTop + отступИконкиДоНазвания * scale);
        float iconTop = ВерхняяГраница(иконка);

        УстановитьНижнююГраницу(ртс, iconTop + отступРТСДоИконки * scale);
        float rtsTop = ВерхняяГраница(ртс);

        УстановитьНижнююГраницу(вес, rtsTop + отступВесаДоРТС * scale);
        float weightTop = ВерхняяГраница(вес);

        УстановитьНижнююГраницу(описание, weightTop + отступОписаниеДоВеса * scale);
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

    private static void УстановитьНижнююГраницу(RectTransform rect, float worldBottomY)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector3 position = rect.position;
        position.y += worldBottomY - corners[0].y;
        rect.position = position;
    }
}
