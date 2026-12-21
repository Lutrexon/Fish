using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ВернутьВремя : MonoBehaviour
{
    public СтопДляИнвентаря стоп;
    public GameObject точка;
    
    // Start is called before the first frame update
    void Start()
    {
        стоп.Стоп = false;
        Time.timeScale = 1f;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        точка.SetActive(true);
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
