using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class СменитьУправление : MonoBehaviour
{
    public TextMeshProUGUI infoText; // UI текст для подсказки
    private bool ждуКлавишу = false;
    private string действие; // например "Jump", "Run", "Crouch"


    public СкриптДляНажатияНаКлавиши скрипт;
    [Header("UI Тексты для отображения клавиш")]
    public TextMeshProUGUI jumpKeyText;
    public TextMeshProUGUI runKeyText;
    public TextMeshProUGUI crouchKeyText;
    public TextMeshProUGUI подбортекст;
    public TextMeshProUGUI взять;
    public TextMeshProUGUI бросить;
    public TextMeshProUGUI вертеть;
    public TextMeshProUGUI выкинутьПр;
    public TextMeshProUGUI Сломать;
    public TextMeshProUGUI Активировать;
    public TextMeshProUGUI Пульс;




    void Awake()
    {
        // Берём ссылку на синглтон
        скрипт = СкриптДляНажатияНаКлавиши.Instance;

        if (скрипт == null)
        {
            Debug.LogError("СкриптДляНажатияНаКлавиши ещё не создан!");
        }
    }


    void Start()
    {
        if (скрипт == null) return;
        // Загружаем сохранённые клавиши
        скрипт.jumpKey = (KeyCode)PlayerPrefs.GetInt("JumpKey", (int)скрипт.jumpKey);
        скрипт.runKey = (KeyCode)PlayerPrefs.GetInt("RunKey", (int)скрипт.runKey);
        скрипт.crouchKey = (KeyCode)PlayerPrefs.GetInt("CrouchKey", (int)скрипт.crouchKey);
        скрипт.collectKey = (KeyCode)PlayerPrefs.GetInt("PickKey", (int)скрипт.collectKey);

        скрипт.TakeKey = (KeyCode)PlayerPrefs.GetInt("CollectKey", (int)скрипт.TakeKey);
        скрипт.ThrowKey = (KeyCode)PlayerPrefs.GetInt("ThrowKey", (int)скрипт.ThrowKey);
        скрипт.TwirlKey = (KeyCode)PlayerPrefs.GetInt("TwirlKey", (int)скрипт.TwirlKey);
       
        скрипт.TrashKey = (KeyCode)PlayerPrefs.GetInt("TrashKey", (int)скрипт.TrashKey);

        скрипт.BreakKey = (KeyCode)PlayerPrefs.GetInt("BreakKey", (int)скрипт.BreakKey);

        скрипт.ActivateKey = (KeyCode)PlayerPrefs.GetInt("ActivateKey", (int)скрипт.ActivateKey);

        скрипт.pulseKey = (KeyCode)PlayerPrefs.GetInt("Puls", (int)скрипт.pulseKey);
        ОбновитьТекущиеКлавиши();
    }

    public void OnEnable()
    {
        infoText.text = "";
    }

    // Метод для UI кнопки
    public void ИзменитьДействие(string действиеНазвания)
    {
        действие = действиеНазвания;
        ждуКлавишу = true;
        infoText.text = ПолучитьТекстПодсказки(действие);
    }

    private string ПолучитьТекстПодсказки(string действие)
    {
        if (ЯзыкСистемы.инстанс == null)
            return "Нажмите клавишу для: " + действие;

        switch (ЯзыкСистемы.инстанс.текущийЯзык)
        {
            case ЯзыкСистемы.Язык.Русский:
                return "Нажмите клавишу для: " + действие;
            case ЯзыкСистемы.Язык.English:
                string actionEng = действие;
                if (действие == "Jump") actionEng = "Jump";
                else if (действие == "Run") actionEng = "Run";
                else if (действие == "Crouch") actionEng = "Crouch";
                else if (действие == "Pickup") actionEng = "Pickup";

                else if (действие == "Take") actionEng = "Take";
                else if (действие == "Throw") actionEng = "Throw";
                else if (действие == "Twirl") actionEng = "Twirl";
                else if (действие == "Withdraw") actionEng = "Withdraw";
                else if (действие == "Break") actionEng = "Break";
                else if (действие == "Activate the tool") actionEng = "Activate the tool";
                else if (действие == "Puls") actionEng = "Puls";

                return "Press key to: " + actionEng;
            default:
                return "Нажмите клавишу для: " + действие;
        }
    }

    void Update()
    {
        if (!ждуКлавишу) return;

        if (Input.anyKeyDown)
        {
            foreach (KeyCode kc in System.Enum.GetValues(typeof(KeyCode)))
            {
                if (Input.GetKeyDown(kc))
                {
                    НазначитьКлавишу(kc);
                    break;
                }
            }
        }
    }

    private void НазначитьКлавишу(KeyCode kc)
    {
        ждуКлавишу = false;

        // Подсказка после назначения
        if (ЯзыкСистемы.инстанс != null)
        {
            if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
                infoText.text = действие + " назначено на: " + kc;
            else
                infoText.text = действие + " is assigned: " + kc;
        }

        // Присваиваем клавиши
        switch (действие)
        {
            case "Jump":
                скрипт.jumpKey = kc;
                PlayerPrefs.SetInt("JumpKey", (int)kc);
                break;
            case "Run":
                скрипт.runKey = kc;
                PlayerPrefs.SetInt("RunKey", (int)kc);
                break;
            case "Crouch":
                скрипт.crouchKey = kc;
                PlayerPrefs.SetInt("CrouchKey", (int)kc);
                break;
            case "Pickup":
                скрипт.collectKey = kc;
                PlayerPrefs.SetInt("PickKey", (int)kc);
                break;
            case "Take": // подбирать предмет
                скрипт.TakeKey = kc; // или Grabber.TakeKey
                PlayerPrefs.SetInt("CollectKey", (int)kc);
                break;
            case "Throw":
                скрипт.ThrowKey = kc;
                PlayerPrefs.SetInt("ThrowKey", (int)kc); 
                break;
            case "Twirl":
                скрипт.TwirlKey = kc;
                PlayerPrefs.SetInt("TwirlKey", (int)kc);
                break;

            case "Withdraw":
                скрипт.TrashKey = kc;
                PlayerPrefs.SetInt("TwirlKey", (int)kc);
                break;

            case "Break":

                скрипт.BreakKey = kc;
                PlayerPrefs.SetInt("BreakKey", (int)kc);

              
                break;

           

               

            case "Activate the tool":
                скрипт.ActivateKey = kc;
                PlayerPrefs.SetInt("ActivateKey", (int)kc);
                break;

            case "Puls":
                скрипт.pulseKey = kc;
                PlayerPrefs.SetInt("PulseKey", (int)kc);
                break;

        }

        PlayerPrefs.Save();
        ОбновитьТекущиеКлавиши();
    }

    private void ОбновитьТекущиеКлавиши()
    {
        if (jumpKeyText != null) jumpKeyText.text = скрипт.jumpKey.ToString();
        if (runKeyText != null) runKeyText.text = скрипт.runKey.ToString();
        if (crouchKeyText != null) crouchKeyText.text = скрипт.crouchKey.ToString();
        if (подбортекст != null) подбортекст.text = скрипт.collectKey.ToString();

        if (взять != null) взять.text = скрипт.TakeKey.ToString();
        if (бросить != null) бросить.text = скрипт.TwirlKey.ToString();
        if (вертеть != null) вертеть.text = скрипт.ThrowKey.ToString();
       

        if (выкинутьПр != null) выкинутьПр.text = скрипт.TrashKey.ToString();


        if (Сломать != null) Сломать.text = скрипт.BreakKey.ToString();

        if (Активировать != null) Активировать.text = скрипт.ActivateKey.ToString();


        if (Пульс != null) Пульс.text = скрипт.pulseKey.ToString();
    }
}