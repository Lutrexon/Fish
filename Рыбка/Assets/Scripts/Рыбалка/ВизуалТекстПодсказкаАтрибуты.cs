using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text.RegularExpressions;

[System.Serializable]
public class ПодсказкаСлово
{
    public string слово;        // слово из текста
    [TextArea] public string пояснение;  // текст подсказки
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
    void Update()
    {
        if (текст == null || панельПодсказки == null || текстПодсказки == null) return;

        текст.ForceMeshUpdate();
        Camera cam = текст.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : камера;
        Vector3 мышь = Input.mousePosition;

        int indexСлова = TMP_TextUtilities.FindIntersectingWord(текст, мышь, cam);

        if (indexСлова != -1)
        {
            активный = this;
        }

        if (indexСлова != -1)
        {
            TMP_WordInfo словоTMP = текст.textInfo.wordInfo[indexСлова];
            string текущееСлово = словоTMP.GetWord();

            // убираем двоеточия и любую пунктуацию
            текущееСлово = Regex.Replace(текущееСлово, @"[^\p{L}\p{N}]", "");

            // ищем подсказку для этого слова
            ПодсказкаСлово подсказка = списокПодсказок.Find(p => p.слово == текущееСлово);

            if (подсказка != null)
            {
                панельПодсказки.gameObject.SetActive(true);

                string финальныйТекст = подсказка.пояснение;

                

                // === Исключения для динамического текста ===
                if (подсказка.слово == "Хрупкая")
                {
                    if (сменить != null && сменить.скрипт != null)
                    {
                        string клавиша = сменить.скрипт.BreakKey.ToString();
                        финальныйТекст = $"«Хрупкая»\nСломайте карту \"{клавиша}\", чтобы активировать её!";
                    }
                    else
                    {
                        финальныйТекст = "Ошибка: нет ссылки на СменитьУправление!";
                    }
                }
                else if (подсказка.слово == "Fragile")
                {
                    if (сменить != null && сменить.скрипт != null)
                    {
                        string клавиша = сменить.скрипт.BreakKey.ToString();
                        финальныйТекст = $"«Fragile»\nBreak the \"{клавиша}\" card to activate it!";
                    }
                    else
                    {
                        финальныйТекст = "Ошибка: нет ссылки на СменитьУправление!";
                    }
                }

                текстПодсказки.text = финальныйТекст;

                // Смещение панели от мыши
                панельПодсказки.position = Input.mousePosition + new Vector3(200, 50, 0);
            }
            else
            {
                if (активный == this)
                    панельПодсказки.gameObject.SetActive(false);
            }
        }
        else
        {
            if (активный == this)
                панельПодсказки.gameObject.SetActive(false);
        }

        if (активный != this) return;
    }

}