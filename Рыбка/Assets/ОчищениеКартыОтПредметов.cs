using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ОчищениеКартыОтПредметов : MonoBehaviour
{
    public СохранениеИгровыхОбъектов сохранениеИгровых;
    public void УдалитьОбъектыСердца()
    {
        // Создаем временный список для удаления, чтобы избежать изменения коллекции во время перебора
        List<СохраняемыйОбъект> дляУдаления = new List<СохраняемыйОбъект>();

        foreach (var obj in сохранениеИгровых.всеОбъектыНаСцене)
        {
            if (obj.ТипID == "Сердце")
            {
                дляУдаления.Add(obj);
            }
        }

        // Удаляем объекты и их GameObject из сцены
        foreach (var obj in дляУдаления)
        {
            Debug.Log("Удаляем объект Сердце с ID: " + obj.IDОбъекта);
            сохранениеИгровых.всеОбъектыНаСцене.Remove(obj);
            if (obj != null && obj.gameObject != null)
                Destroy(obj.gameObject);
        }
        сохранениеИгровых.СохранитьОбъекты();
    }
}
