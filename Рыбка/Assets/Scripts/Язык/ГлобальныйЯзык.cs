using UnityEngine;
using System;
using System.Collections.Generic;

public class ЯзыкСистемы : MonoBehaviour
{
    public static ЯзыкСистемы инстанс;

    public enum Язык { Русский, English }
    public Язык текущийЯзык = Язык.Русский;

    public static event Action ЯзыкСменён;

    // 🔥 Храним все локализаторы
    public List<ЛокализацияОбычногоТекста> всеТексты = new List<ЛокализацияОбычногоТекста>();

    void Awake()
    {
        if (инстанс == null)
        {
            инстанс = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public void ДобавитьТекст(ЛокализацияОбычногоТекста t)
    {
        if (!всеТексты.Contains(t))
            всеТексты.Add(t);
    }

    public void УдалитьТекст(ЛокализацияОбычногоТекста t)
    {
        if (всеТексты.Contains(t))
            всеТексты.Remove(t);
    }

    public void ПереключитьЯзык()
    {
        текущийЯзык = (текущийЯзык == Язык.Русский) ? Язык.English : Язык.Русский;

        // 🔥 Берём синглтон СменитьЯзык
        СменитьЯзык сменить = СменитьЯзык.инстанс;
        if (сменить != null)
            сменить.ОбновитьРамки();

        // событие для всех подписчиков
        ЯзыкСменён?.Invoke();

        // 🔥 Обновляем все тексты
        foreach (var t in всеТексты)
            if (t != null)
                t.ОбновитьТекст();
    }
}