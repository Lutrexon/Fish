using UnityEngine;

public class МоиИнвентари : MonoBehaviour
{
    [Header("Список инвентарей (0 = первый, 1 = второй и т.д.)")]
    public GameObject[] инвентари;

    [Header("Клавиши переключения")]
    public KeyCode клавиша1 = KeyCode.Alpha1;
    public KeyCode клавиша2 = KeyCode.Alpha2;
    public KeyCode клавиша3 = KeyCode.Alpha3;
    public KeyCode клавиша4 = KeyCode.Alpha4;
    public АдаптерДляАктивированногоПредмета адаптер;
    public СтопДляИнвентаря инвентарь;
    private int активный = -1;

    private void Start()
    {
        // Включаем первый инвентарь по умолчанию
        if (инвентари != null && инвентари.Length > 0)
        {
            ПоказатьИнвентарь(0);
        }
    }

    private void Update()
    {
        if (инвентарь.Стоп)
        {
            return;
        }
        if (адаптер.естьБлокировка)
        {
            return;
        }
        if (Input.GetKeyDown(клавиша1)) ПоказатьИнвентарь(0);
        if (Input.GetKeyDown(клавиша2)) ПоказатьИнвентарь(1);
        if (Input.GetKeyDown(клавиша3)) ПоказатьИнвентарь(2);
        if (Input.GetKeyDown(клавиша4)) ПоказатьИнвентарь(3);

        if (активный >= 0 && активный < инвентари.Length && инвентари[активный] != null)
        {
           
        }
    }

    private void ПоказатьИнвентарь(int индекс)
    {
        if (инвентари == null || инвентари.Length == 0) return;
        if (индекс < 0 || индекс >= инвентари.Length) return;

        for (int i = 0; i < инвентари.Length; i++)
        {
            if (инвентари[i] != null)
                инвентари[i].SetActive(i == индекс);
        }

        активный = индекс;
    }

    public int ПолучитьАктивныйИнвентарь()
    {
        return активный;
    }
}