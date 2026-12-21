using UnityEngine;
using System.Collections.Generic;
using System.IO;
public class Инвентарь : MonoBehaviour
{
    public static Инвентарь Инстанс;

    [Header("🔧 Настройки")]
    public int максСлотов = 20;

    [Header("📦 Элементы")]
    public List<ЭлементИнвентаря> элементы = new List<ЭлементИнвентаря>();

    [Header("🎯 UI слоты")]
    public СлотИнвентаря[] слоты;
    public event System.Action Обновлен;
   
   

 
    private void Awake()
    {
        Инстанс = this;
       
    }

    public void ОбновитьUI()
    {
        if (слоты == null || слоты.Length == 0) return;

        // Копируем список элементов
        var remainingElements = new List<ЭлементИнвентаря>(элементы);

        // Получаем слоты в порядке их текущей иерархии
        СлотИнвентаря[] слотыПоИерархии = new СлотИнвентаря[слоты.Length];
        слоты.CopyTo(слотыПоИерархии, 0);

        System.Array.Sort(слотыПоИерархии, (a, b) =>
            a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex())
        );

        // Заполняем слоты по иерархии
        for (int i = 0; i < слотыПоИерархии.Length; i++)
        {
            if (remainingElements.Count > 0)
            {
                слотыПоИерархии[i].Установить(remainingElements[0]);
                remainingElements.RemoveAt(0);
            }
            else
            {
                слотыПоИерархии[i].Очистить();
            }
        }
    }
    public void ВызватьОбновление()
    {
        ОбновитьUI();
        Обновлен?.Invoke();
    }
    

}