using UnityEngine;

public class МенюИгры : MonoBehaviour
{
    [Header("Главное меню")]
    public GameObject главноеМеню;

    [Header("Другие плашки, которые блокируют меню")]
    public GameObject[] другиеПлашки;

    public СтопДляИнвентаря стоп;
    public ТочкаСбора точка;
    public АдаптерДляАктивированногоПредмета адаптер;
    public bool Переключатель;
    public GameObject Чары;
    void Update()
    {
        if (ЛучМагазина.EscapeЗанят)
        {
            ЛучМагазина.EscapeЗанят = false; // 🧹 очистка
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (адаптер.естьБлокировка)
            {
                return;
            }
           
            // Проверяем, что ни одна другая плашка не активна
            bool естьАктивнаяПлашка = false;
            foreach (GameObject плашка in другиеПлашки)
            {
                if (плашка != null && плашка.activeSelf)
                {
                    естьАктивнаяПлашка = true;
                    break;
                }
            }

            if (!естьАктивнаяПлашка)
            {
                ПереключитьМеню();
            }
        }
    }

    // Метод для открытия/закрытия меню
    public void ПереключитьМеню()
    {
        if (главноеМеню == null || стоп == null) return;

        bool сейчасОткрыто = главноеМеню.activeSelf;

        главноеМеню.SetActive(!сейчасОткрыто);

        // Если меню открылось — блокируем вращение, ставим стоп и останавливаем время
        if (!сейчасОткрыто)
        {
            ИгрокКамера.блокировкаВращенияПослеEscape = true;
            стоп.Стоп = true;
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            точка.Запрет = true;
            Чары.gameObject.SetActive(false);


        }
        else // Меню закрыто кнопкой «Продолжить» — снимаем стоп и запускаем время
        {
            // Разрешаем вращение только после явного продолжения игры.
            // Блокировку улова не трогаем: она снимается системой возврата поплавка.
            ИгрокКамера.блокировкаВращенияПослеEscape = false;

            стоп.Стоп = false;
            Time.timeScale = 1f;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            точка.Запрет = false;
            Чары.gameObject.SetActive(true);

        }
    }
}