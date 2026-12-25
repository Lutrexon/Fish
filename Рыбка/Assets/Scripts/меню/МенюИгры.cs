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

    public void Start()
    {
        ВосстановитьУправлениеПослеEscape();
    }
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
            ВосстановитьУправлениеПослеEscape();
        }
    }

    // Общий сброс состояния, которое Escape снимает при повторном нажатии.
    // Вызывается также кнопкой OK после закрытия окна улова.
    public void ВосстановитьУправлениеПослеEscape()
    {
        Time.timeScale = 1f;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        ИгрокКамера.блокировкаВращенияПослеEscape = false;
        УправлениеПоплавком менеджерПоплавка = FindObjectOfType<УправлениеПоплавком>();

        if (менеджерПоплавка != null && менеджерПоплавка.БлокироватьРучнойВозврат)
            return;

 

        if (стоп != null)
        {
            стоп.Стоп = false;
            
        }
        else
        {
           
        }


       

        точка.Запрет = false;

      

        if (Чары != null)
            Чары.SetActive(true);

     
    }
}