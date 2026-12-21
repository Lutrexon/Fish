using UnityEngine;

public class СохраняемыйОбъект : MonoBehaviour
{
    [Header("Уникальный ID объекта")]
    public string IDОбъекта; // теперь можно присваивать
    public string ТипID;
    public Vector3 ПолучитьПозицию()
    {
        return transform.position;
    }

    public void УстановитьПозицию(Vector3 позиция)
    {
        transform.position = позиция;
    }

    private void Reset()
    {
        // Авто-генерация ID при добавлении компонента на сцену
        if (string.IsNullOrEmpty(IDОбъекта))
            IDОбъекта = System.Guid.NewGuid().ToString();
    }

    private void Start()
    {
        ПроверитьИДНаУникальность();
    }

    private void ПроверитьИДНаУникальность()
    {
        if (string.IsNullOrEmpty(IDОбъекта))
        {
            IDОбъекта = System.Guid.NewGuid().ToString();
            return;
        }

        СохраняемыйОбъект[] все = FindObjectsOfType<СохраняемыйОбъект>();

        int счетчик = 1;
        string базовыйID = IDОбъекта;

        bool конфликт;

        do
        {
            конфликт = false;

            foreach (var obj in все)
            {
                if (obj != this && obj.IDОбъекта == IDОбъекта)
                {
                    конфликт = true;
                    IDОбъекта = базовыйID + счетчик.ToString("D3");
                    счетчик++;
                    break;
                }
            }

        } while (конфликт);
    }
}