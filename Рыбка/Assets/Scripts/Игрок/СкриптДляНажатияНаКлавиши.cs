using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class СкриптДляНажатияНаКлавиши : MonoBehaviour
{
    public static СкриптДляНажатияНаКлавиши Instance { get; private set; }


    public KeyCode ActivateKey = KeyCode.Mouse0;
    public KeyCode runKey = KeyCode.LeftShift;
    public KeyCode TakeKey = KeyCode.Mouse0;   // Взять/Отпустить
    public KeyCode ThrowKey = KeyCode.Mouse1;  // Бросить
    public KeyCode TwirlKey = KeyCode.Mouse2;  // Вращение
    public KeyCode TrashKey = KeyCode.Q;
    public KeyCode BreakKey = KeyCode.F;
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode crouchKey = KeyCode.LeftControl;
    public KeyCode collectKey = KeyCode.E;
    public KeyCode pulseKey = KeyCode.C;
    // Start is called before the first frame update
    void Start()
    {
        TrashKey = (KeyCode)PlayerPrefs.GetInt("TrashKey", (int)TrashKey);
        ActivateKey = (KeyCode)PlayerPrefs.GetInt("ActivateKey", (int)ActivateKey);
        runKey = (KeyCode)PlayerPrefs.GetInt("RunKey", (int)runKey);
        BreakKey = (KeyCode)PlayerPrefs.GetInt("BreakKey", (int)BreakKey);
        TakeKey = (KeyCode)PlayerPrefs.GetInt("CollectKey", (int)TakeKey);
        ThrowKey = (KeyCode)PlayerPrefs.GetInt("ThrowKey", (int)ThrowKey);
        TwirlKey = (KeyCode)PlayerPrefs.GetInt("TwirlKey", (int)TwirlKey);
        jumpKey = (KeyCode)PlayerPrefs.GetInt("JumpKey", (int)jumpKey);
        crouchKey = (KeyCode)PlayerPrefs.GetInt("CrouchKey", (int)crouchKey);
        collectKey = (KeyCode)PlayerPrefs.GetInt("PickKey", (int)collectKey);
        pulseKey=(KeyCode)PlayerPrefs.GetInt("PulseKey",(int)pulseKey);
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // если хочешь, чтобы клавиши сохранялись между сценами
        }
        else
        {
            Destroy(gameObject);
        }
    }


  


    // Update is called once per frame
    void Update()
    {
        
    }
}
