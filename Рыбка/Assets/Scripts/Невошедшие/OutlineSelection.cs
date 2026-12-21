using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class OutlineSelection : MonoBehaviour
{
 void Start()
    {
        // Проверяем есть ли Outline
        Outline outline = GetComponent<Outline>();

        if (outline == null)
            outline = gameObject.AddComponent<Outline>();

        outline.enabled = true;
        outline.OutlineColor = Color.magenta;
        outline.OutlineWidth = 7f;
    }

}
