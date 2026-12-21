using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class ПодстроитьРазмеры : MonoBehaviour
{
    [Header("Image источник для проекции")]
    public Image источникРазмеров;

    [Header("Цель, куда проецировать")]
    public RectTransform цель;

    private void Update()
    {
        if (источникРазмеров == null || цель == null) return;

        RectTransform rtSource = источникРазмеров.GetComponent<RectTransform>();
        if (rtSource == null) return;

        // Проецируем позицию
      

     

    
    }
}