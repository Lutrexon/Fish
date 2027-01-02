using UnityEngine;

/// <summary>
/// Редакторская компоновка карточки улова.
/// В Play Mode геометрию не меняет: OnValidate работает только вне игры.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class КомпоновкаДанныхПредметаУлова : MonoBehaviour
{
    [Header("Контейнеры")]
    [SerializeField] private RectTransform основнойКонтейнер;
    [SerializeField] private RectTransform контейнерОписания;

    [Header("Элементы основной группы")]
    [SerializeField] private RectTransform название;
    [SerializeField] private RectTransform иконка;
    [SerializeField] private RectTransform панельХарактеристик;
    [SerializeField] private RectTransform вес;

    [Header("Описание")]
    [SerializeField] private RectTransform описание;

    [Header("Расстояния между элементами (UI units)")]
    [Min(0f)] [SerializeField] private float названиеДоИконки = 24f;
    [Min(0f)] [SerializeField] private float иконкаДоПанели = 24f;
    [Min(0f)] [SerializeField] private float панельДоВеса = 20f;
    [Min(0f)] [SerializeField] private float весДоОписания = 56f;

    [Header("Положение")]
    [SerializeField] private float верхняяПозиция = 350f;
    [SerializeField] private float ширинаОсновнойГруппы = 820f;
    [SerializeField] private float ширинаКонтейнераОписания = 760f;

    private void OnValidate()
    {
        if (Application.isPlaying)
            return;

        ПрименитьКомпоновку();
    }

    [ContextMenu("Применить компоновку в Edit Mode")]
    public void ПрименитьКомпоновку()
    {
        if (Application.isPlaying || основнойКонтейнер == null ||
            контейнерОписания == null || название == null ||
            иконка == null || панельХарактеристик == null ||
            вес == null || описание == null)
            return;

        float высотаНазвания = Высота(название);
        float высотаИконки = Высота(иконка);
        float высотаПанели = Высота(панельХарактеристик);
        float высотаВеса = Высота(вес);
        float высотаОписания = Высота(описание);

        основнойКонтейнер.anchorMin = основнойКонтейнер.anchorMax = new Vector2(0.5f, 0.5f);
        основнойКонтейнер.pivot = new Vector2(0.5f, 1f);
        основнойКонтейнер.anchoredPosition = new Vector2(0f, верхняяПозиция);
        основнойКонтейнер.sizeDelta = new Vector2(ширинаОсновнойГруппы,
            высотаНазвания + высотаИконки + высотаПанели + высотаВеса +
            названиеДоИконки + иконкаДоПанели + панельДоВеса);

        float cursor = 0f;
        Разместить(название, ref cursor, высотаНазвания, 0f);
        Разместить(иконка, ref cursor, высотаИконки, названиеДоИконки);
        Разместить(панельХарактеристик, ref cursor, высотаПанели, иконкаДоПанели);
        Разместить(вес, ref cursor, высотаВеса, панельДоВеса);

        контейнерОписания.anchorMin = контейнерОписания.anchorMax = new Vector2(0.5f, 0.5f);
        контейнерОписания.pivot = new Vector2(0.5f, 1f);
        контейнерОписания.anchoredPosition = new Vector2(0f,
            верхняяПозиция - основнойКонтейнер.sizeDelta.y - весДоОписания);
        контейнерОписания.sizeDelta = new Vector2(ширинаКонтейнераОписания, высотаОписания);

        описание.anchorMin = описание.anchorMax = new Vector2(0.5f, 1f);
        описание.pivot = new Vector2(0.5f, 1f);
        описание.anchoredPosition = Vector2.zero;
    }

    private static float Высота(RectTransform rect)
    {
        return rect != null ? Mathf.Abs(rect.rect.height) : 0f;
    }

    private static void Разместить(RectTransform rect, ref float cursor, float height, float gap)
    {
        cursor -= gap;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, cursor - height * 0.5f);
        cursor -= height;
    }
}
