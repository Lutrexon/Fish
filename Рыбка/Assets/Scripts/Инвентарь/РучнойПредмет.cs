using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class РучнойПредмет : MonoBehaviour
{
    public ФормаИнвентаря формаИнвентаря;

    [Header("Номер инвентаря, к которому относится этот предмет")]
    public int мойНомерИнвентаря = 0;

    public МоиИнвентари моиИнвентари; // ссылка на контроллер инвентарей

    // Кэш: имя объекта -> сам объект
    private Dictionary<string, GameObject> кэшОбъектов = new Dictionary<string, GameObject>();

    void Start()
    {
        if (формаИнвентаря == null)
            формаИнвентаря = FindObjectOfType<ФормаИнвентаря>();

        if (моиИнвентари == null)
            моиИнвентари = FindObjectOfType<МоиИнвентари>();

        // Проверяем сразу при старте
        ПроверитьИОбновитьПредмет();
    }

    void Update()
    {
        ПроверитьИОбновитьПредмет();
    }

    private void ПроверитьИОбновитьПредмет()
    {
        // 1️⃣ Проверяем, активен ли наш инвентарь
        bool мойИнвАктивен = моиИнвентари != null && моиИнвентари.ПолучитьАктивныйИнвентарь() == мойНомерИнвентаря;

        if (!мойИнвАктивен)
        {
            foreach (var go in кэшОбъектов.Values)
                if (go != null) go.SetActive(false);
            return;
        }

        if (формаИнвентаря == null) return;

        int активныйСлот = формаИнвентаря.активныйСлот;

        if (формаИнвентаря.transform.childCount == 0 || активныйСлот < 0 || активныйСлот >= формаИнвентаря.transform.childCount)
        {
            foreach (var go in кэшОбъектов.Values)
                if (go != null) go.SetActive(false);
            return;
        }

        Transform слот = формаИнвентаря.transform.GetChild(активныйСлот);
        СлотИнвентаря slotComp = слот.GetComponent<СлотИнвентаря>();
        if (slotComp == null) return;

        ЭлементИнвентаря эл = slotComp.содержимое;
        if (эл == null || эл.предмет == null)
        {
            foreach (var go in кэшОбъектов.Values)
                if (go != null) go.SetActive(false);
            return;
        }

        Предмет предмет = эл.предмет;
        if (string.IsNullOrEmpty(предмет.ПредметРуки))
        {
            foreach (var go in кэшОбъектов.Values)
                if (go != null) go.SetActive(false);
            return;
        }

        // Включаем объект
        GameObject obj;
        if (!кэшОбъектов.TryGetValue(предмет.ПредметРуки, out obj) || obj == null)
        {
            obj = НайтиОбъектНаСцене(предмет.ПредметРуки);
            if (obj != null) кэшОбъектов[предмет.ПредметРуки] = obj;
        }

        if (obj != null)
        {
            obj.SetActive(true);
            ОбновитьУрон(obj, предмет);
        }

        // Выключаем остальные
        foreach (var kvp in кэшОбъектов)
        {
            if (kvp.Key != предмет.ПредметРуки && kvp.Value != null)
                kvp.Value.SetActive(false);
        }
    }
    private void ОбновитьУрон(GameObject obj, Предмет предмет)
    {
        if (предмет == null) return;
        if (предмет.Урон <= 0f) return;

        // Ищем дочерний объект "урон"
        Transform уронТрансформ = obj.transform.Find("урон");
        if (уронТрансформ == null) return;

        // Ищем скрипт ДубинкаУдар
        ДубинкаУдар дубинка = уронТрансформ.GetComponent<ДубинкаУдар>();
        if (дубинка == null) return;

        // Назначаем урон из предмета
        дубинка.урон = предмет.Урон;
    }
    private GameObject НайтиОбъектНаСцене(string имя)
    {
        GameObject[] всеОбъекты = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var go in всеОбъекты)
        {
            if (go.scene.isLoaded && go.name == имя) return go;
        }
        return null;
    }
}