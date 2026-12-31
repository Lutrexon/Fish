using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text.RegularExpressions;

[System.Serializable]
public class ПодсказкаСлово
{
    public string слово;
    [TextArea] public string пояснение;
}

public class ВизуалТекстПодсказкаАтрибуты : MonoBehaviour
{
    [Header("TextMeshPro и подсказка")]
    public TMP_Text текст;
    public RectTransform панельПодсказки;
    public TMP_Text текстПодсказки;
    public Camera камера;

    [Header("Список слов с подсказками")]
    public List<ПодсказкаСлово> списокПодсказок;
    public СменитьУправление сменить;

    public static ВизуалТекстПодсказкаАтрибуты активный;

    private void Update()
    {
        if (текст == null || панельПодсказки == null || текстПодсказки == null || списокПодсказок == null)
            return;

        текст.ForceMeshUpdate();

        Camera cameraТекста = текст.canvas != null &&
            текст.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : камера;

        int indexСлова = TMP_TextUtilities.FindIntersectingWord(текст, Input.mousePosition, cameraТекста);

        if (indexСлова != -1)
            активный = this;

        if (indexСлова != -1)
        {
            TMP_WordInfo словоTMP = текст.textInfo.wordInfo[indexСлова];
            string текущееСлово = Regex.Replace(словоTMP.GetWord(), @"[^\p{L}\p{N}]", "");

            ПодсказкаСлово подсказка = списокПодсказок.Find(p => p != null && p.слово == текущееСлово);
            if (подсказка != null)
            {
                string финальныйТекст = подсказка.пояснение;

                if (подсказка.слово == "Хрупкая")
                {
                    if (сменить != null && сменить.скрипт != null)
                    {
                        string клавиша = сменить.скрипт.BreakKey.ToString();
                        финальныйТекст = $"«Хрупкая»\nСломайте карту \"{клавиша}\", чтобы активировать её!";
                    }
                    else финальныйТекст = "Ошибка: нет ссылки на СменитьУправление!";
                }
                else if (подсказка.слово == "Fragile")
                {
                    if (сменить != null && сменить.скрипт != null)
                    {
                        string клавиша = сменить.скрипт.BreakKey.ToString();
                        финальныйТекст = $"«Fragile»\nBreak the \"{клавиша}\" card to activate it!";
                    }
                    else финальныйТекст = "Error: no СменитьУправление reference!";
                }

                панельПодсказки.gameObject.SetActive(true);
                текстПодсказки.text = финальныйТекст;
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(панельПодсказки);
                ОбновитьПоложениеПодсказки(Input.mousePosition);
            }
            else if (активный == this)
            {
                панельПодсказки.gameObject.SetActive(false);
            }
        }
        else if (активный == this)
        {
            панельПодсказки.gameObject.SetActive(false);
        }

        if (активный != this) return;
    }

    private void ОбновитьПоложениеПодсказки(Vector2 позицияМыши)
    {
        RectTransform родитель = панельПодсказки.parent as RectTransform;
        if (родитель == null) return;

        Canvas canvas = панельПодсказки.GetComponentInParent<Canvas>();
        Canvas корневойCanvas = canvas != null ? canvas.rootCanvas : null;
        Camera uiCamera = корневойCanvas == null ||
            корневойCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : (камера != null ? камера : корневойCanvas.worldCamera);

        Vector3[] углы = new Vector3[4];
        панельПодсказки.GetWorldCorners(углы);

        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);

        for (int i = 0; i < углы.Length; i++)
        {
            Vector2 экранныйУгол = RectTransformUtility.WorldToScreenPoint(uiCamera, углы[i]);
            min = Vector2.Min(min, экранныйУгол);
            max = Vector2.Max(max, экранныйУгол);
        }

        Vector2 размер = max - min;
        Vector2 pivot = панельПодсказки.pivot;
        Rect границыЭкрана = uiCamera != null
            ? uiCamera.pixelRect
            : new Rect(0f, 0f, Screen.width, Screen.height);

        const float отступОтМыши = 16f;
        const float отступСверху = 50f;
        const float безопасныйОтступ = 12f;

        float x;
        float левыйКрайСправа = позицияМыши.x + отступОтМыши;

        // Сначала пробуем показать подсказку справа. Если она не помещается,
        // располагаем её слева от курсора.
        if (левыйКрайСправа + размер.x <= границыЭкрана.xMax - безопасныйОтступ)
        {
            x = левыйКрайСправа + размер.x * pivot.x;
        }
        else
        {
            float правыйКрайСлева = позицияМыши.x - отступОтМыши;
            if (правыйКрайСлева - размер.x >= границыЭкрана.xMin + безопасныйОтступ)
                x = правыйКрайСлева - размер.x * (1f - pivot.x);
            else
                x = границыЭкрана.center.x;
        }

        float y = позицияМыши.y + отступСверху;
        float minY = границыЭкрана.yMin + безопасныйОтступ + размер.y * pivot.y;
        float maxY = границыЭкрана.yMax - безопасныйОтступ - размер.y * (1f - pivot.y);

        if (minY <= maxY)
            y = Mathf.Clamp(y, minY, maxY);
        else
            y = границыЭкрана.center.y;

        float minX = границыЭкрана.xMin + безопасныйОтступ + размер.x * pivot.x;
        float maxX = границыЭкрана.xMax - безопасныйОтступ - размер.x * (1f - pivot.x);
        if (minX <= maxX)
            x = Mathf.Clamp(x, minX, maxX);
        else
            x = границыЭкрана.center.x;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            родитель, new Vector2(x, y), uiCamera, out Vector3 worldPosition))
        {
            панельПодсказки.position = worldPosition;
        }
    }
}
