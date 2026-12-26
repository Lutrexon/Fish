using UnityEngine;

public class ЛучМагазина : MonoBehaviour
{
    public bool передНамиМагазин;

    private int магазинКонтакты;
    private int границаКонтакты;
    public ТочкаСбора точка;

    public АдаптерДляАктивированногоПредмета адаптер;
    public СтопДляИнвентаря стоп;
    public GameObject ПанельМагазин;
  

    public static bool EscapeЗанят;
    public bool магазинОткрыт;

    public GameObject меню;
    public bool ЗакрытьСостояние;

    void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Границы") && other.gameObject.activeSelf)
        {
            передНамиМагазин = false;
            return;
        }
          

        if (other.CompareTag("МагазинЛуч") && other.gameObject.activeSelf)
            передНамиМагазин = true;

        

      
    }

    void OnTriggerExit(Collider other)
    {
        
            if (other.CompareTag("МагазинЛуч") && other.gameObject.activeSelf)
            передНамиМагазин = false;

          



    }

 


    private void Update()
    {
        // Если меню активно или закрыто состоянием — дальше ничего
        if (меню.activeSelf || ЗакрытьСостояние)
        {
            передНамиМагазин = false;
            if (магазинОткрыт)
                ЗакрытьМагазин(); // Автоматически закрываем магазин

            return;
        }

        // ESC — закрывает магазин
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (магазинОткрыт)
            {
                EscapeЗанят = true;
                ЗакрытьМагазин();
            }
            return;
        }

        // если есть блокировка — дальше ничего
        if (адаптер.естьБлокировка)
            return;

        // CollectKey — открыть / закрыть
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.collectKey))
        {
            if (магазинОткрыт)
            {
                ЗакрытьМагазин();
            }
            else if (передНамиМагазин)
            {
                ОткрытьМагазин();
            }
        }
    }
    private void ОткрытьМагазин()
    {
        // Если состояние закрыто — не открываем
        if (ЗакрытьСостояние)
            return;

        магазинОткрыт = true;
        ИгрокКамера.блокировкаВращенияИзМагазина = true;

        ПанельМагазин.SetActive(true);
        стоп.Стоп = true;
        Time.timeScale = 0f;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        точка.Запрет = true;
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

        точка.Запрет = false;
    }
}