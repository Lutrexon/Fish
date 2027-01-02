using UnityEngine;

/// <summary>
/// Редактируемые вертикальные расстояния между элементами карточки улова.
/// Добавляется на объект «Данные предмета». Изменяет только положение элементов.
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

    private void OnEnable() => ПрименитьОтступы();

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

        // Положительный отступ оставляет зазор, отрицательный создаёт наложение.
        // Используем фактические крайние углы, а не индексы GetWorldCorners:
        // при отрицательном scale порядок углов визуально переворачивается.
        float единицаCanvas = Mathf.Max(0.0001f, transform.TransformVector(Vector3.up).magnitude);

        float верхНазвания = ВерхняяГраница(название);
        УстановитьНижнююГраницу(иконка, верхНазвания + отступИконкиДоНазвания * единицаCanvas);

        float верхИконки = ВерхняяГраница(иконка);
        УстановитьНижнююГраницу(ртс, верхИконки + отступРТСДоИконки * единицаCanvas);

        float верхРТС = ВерхняяГраница(ртс);
        УстановитьНижнююГраницу(вес, верхРТС + отступВесаДоРТС * единицаCanvas);

        float верхВеса = ВерхняяГраница(вес);
        УстановитьНижнююГраницу(описание, верхВеса + отступОписаниеДоВеса * единицаCanvas);
    }

    private static float ВерхняяГраница(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float maxY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            maxY = Mathf.Max(maxY, corners[i].y);
        return maxY;
    }

    private static void УстановитьНижнююГраницу(RectTransform rect, float targetWorldY)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float minY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            minY = Mathf.Min(minY, corners[i].y);

        // Меняем только мировую позицию. Rotation и scale самого элемента и его родителей
        // не сбрасываются и не нормализуются.
        Vector3 position = rect.position;
        position.y += targetWorldY - minY;
        rect.position = position;
    }
}
