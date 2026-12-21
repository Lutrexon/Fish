using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public enum РедкостьУдочки
{
    Обычный,
    Редкий,
    Эпический,
    Легендарный
}

public class РедкостныйТип : MonoBehaviour
{
    public РедкостьУдочки редкость = РедкостьУдочки.Обычный;
}
