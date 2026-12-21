using UnityEngine;

public class РучнаяЗаглушка : MonoBehaviour
{
    [Header("Формы 4-х инвентарей")]
    public ФормаИнвентаря форма0;
    public ФормаИнвентаря форма1;
    public ФормаИнвентаря форма2;
    public ФормаИнвентаря форма3;

    [Header("Номера под каждую форму")]
    public int номер0 = 0;
    public int номер1 = 1;
    public int номер2 = 2;
    public int номер3 = 3;

    [Header("Система всех инвентарей")]
    public МоиИнвентари моиИнвентари;

    [Header("Флаг — можно ли держать ручной предмет?")]
    public bool заглушкаДляСбора = false;

    private void Start()
    {
        if (моиИнвентари == null)
            моиИнвентари = FindObjectOfType<МоиИнвентари>();
    }

    private void Update()
    {
        ОбновитьЗаглушку();
    }

    private void ОбновитьЗаглушку()
    {
        заглушкаДляСбора = false;

        if (моиИнвентари == null) return;

        int активный = моиИнвентари.ПолучитьАктивныйИнвентарь();

        ФормаИнвентаря форма = null;

        // 1️⃣ Определяем какая форма активна
        switch (активный)
        {
            case 0: форма = форма0; break;
            case 1: форма = форма1; break;
            case 2: форма = форма2; break;
            case 3: форма = форма3; break;
        }

        if (форма == null) return;

        // 2️⃣ Проверяем активный слот
        int слот = форма.активныйСлот;
        if (слот < 0 || слот >= форма.transform.childCount) return;

        var слотGO = форма.transform.GetChild(слот);
        var comp = слотGO.GetComponent<СлотИнвентаря>();
        if (comp == null || comp.содержимое == null) return;

        var эл = comp.содержимое;
        if (эл.предмет == null) return;

        // 3️⃣ Проверяем флаг ScriptableObject
        if (эл.предмет.Ручной == true)
        {
            заглушкаДляСбора = true;
        }
    }
}