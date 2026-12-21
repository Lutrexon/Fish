using System.Collections.Generic;
using UnityEngine;

public class РасчетРедкости : MonoBehaviour
{
    [Header("Все игровые объекты, у которых есть редкость")]
    public List<GameObject> объекты = new List<GameObject>();

    [Header("Текущая активная редкость")]
    public РедкостьУдочки текущаяРедкость = РедкостьУдочки.Обычный;

    void Update()
    {
        foreach (var obj in объекты)
        {
            if (obj != null && obj.activeInHierarchy)
            {
                var тип = obj.GetComponent<РедкостныйТип>();
                if (тип != null)
                {
                    текущаяРедкость = тип.редкость;
                    return;
                }
            }
        }
    }
}