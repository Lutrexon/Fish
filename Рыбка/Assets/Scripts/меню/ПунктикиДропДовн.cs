using System.Collections.Generic;
using TMPro;
using UnityEngine;

[System.Serializable]
public class ЛокПункт
{
    public string русский;
    public string english;
}

public class ПунктикиДропДовн : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    [Header("Пункты локализации")]
    public List<ЛокПункт> пункты = new List<ЛокПункт>();

    void Awake()
    {
        if (dropdown == null)
            dropdown = GetComponent<TMP_Dropdown>();

        // если список пуст — берем начальные пункты как русский язык
        if (пункты.Count == 0 && dropdown.options.Count > 0)
        {
            foreach (var opt in dropdown.options)
            {
                пункты.Add(new ЛокПункт()
                {
                    русский = opt.text,
                    english = opt.text
                });
            }
        }
    }

    void Start()
    {
        ОбновитьЯзык();
    }

    void OnEnable()
    {
        ЯзыкСистемы.ЯзыкСменён += ОбновитьЯзык;
    }

    void OnDisable()
    {
        ЯзыкСистемы.ЯзыкСменён -= ОбновитьЯзык;
    }

    public void ОбновитьЯзык()
    {
        dropdown.options.Clear();

        foreach (var п in пункты)
        {
            string текст = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
                ? п.русский
                : п.english;

            dropdown.options.Add(new TMP_Dropdown.OptionData(текст));
        }

        dropdown.RefreshShownValue();
    }
}