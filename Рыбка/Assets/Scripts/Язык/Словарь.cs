using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Словарь
{
    private static readonly Dictionary<string, string> ru = new()
    {
        { "PLAY", "Играть" },
        { "EXIT", "Выход" },
        { "Your catch:", "Ваш улов:" }
    };

    private static readonly Dictionary<string, string> en = new()
    {
        { "PLAY", "Play" },
        { "EXIT", "Exit" },
        { "Your catch:", "Your catch:" },

    };

    public static string ПолучитьСтроку(string ключ, ЯзыкСистемы.Язык язык)
    {
        return язык == ЯзыкСистемы.Язык.Русский
            ? ru[ключ]
            : en[ключ];
    }
}