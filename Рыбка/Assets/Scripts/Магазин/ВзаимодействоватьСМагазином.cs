using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ВзаимодействоватьСМагазином : MonoBehaviour
{
    public Transform лучОбъект;
    public Vector3 размерЛуча = new Vector3(0.5f, 0.5f, 2f);
    public LayerMask слойПредметов;
    public LayerMask слойГраниц;
    public АдаптерДляАктивированногоПредмета адаптер;
    public СтопДляИнвентаря стоп;
    public GameObject ПанельМагазин;
    public GameObject точка;

    public static bool EscapeЗанят;
    private bool магазинОткрыт;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (магазинОткрыт)
                EscapeЗанят = true;

            ЗакрытьМагазин();
            return;
        }

        if (!Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.collectKey))
            return;

        if (адаптер.естьБлокировка)
            return;

        // 🔴 если магазин открыт — просто закрываем
        if (магазинОткрыт)
        {
            ЗакрытьМагазин();
            return;
        }

        // 🟥 ПРОВЕРКА ГРАНИЦ (ЕСЛИ КАСАЕМСЯ — ВЫХОДИМ)
        Collider[] границы = Physics.OverlapBox(
            лучОбъект.position,
            размерЛуча / 2,
            лучОбъект.rotation,
            слойГраниц
        );

        if (границы.Length > 0)
            return; // ❌ граница есть — магазин не открываем

        // 🟢 ПРОВЕРКА ПРЕДМЕТОВ
        Collider[] предметы = Physics.OverlapBox(
            лучОбъект.position,
            размерЛуча / 2,
            лучОбъект.rotation,
            слойПредметов
        );

        foreach (var col in предметы)
        {
            if (col.isTrigger) continue;
            if (!col.CompareTag("Магазин")) continue;

            ОткрытьМагазин();
            break;
        }
    }

    private void ОткрытьМагазин()
    {
        магазинОткрыт = true;
        ИгрокКамера.блокировкаВращенияИзМагазина = true;

        ПанельМагазин.SetActive(true);
        стоп.Стоп = true;
        Time.timeScale = 0f;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        точка.SetActive(false);
    }

    private void ЗакрытьМагазин()
    {
        магазинОткрыт = false;
        ИгрокКамера.блокировкаВращенияИзМагазина = false;

        ПанельМагазин.SetActive(false);
        стоп.Стоп = false;
        Time.timeScale = 1f;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        точка.SetActive(true);
    }
}