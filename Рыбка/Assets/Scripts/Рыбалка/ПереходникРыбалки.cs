using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ПереходникРыбалки : MonoBehaviour
{
    
    public Удочка удочка;
    public Poplavok poplavok;
    public Slider СлайдерПоплавка;
    public Slider Предслайдер;
    public МодделерПодсекания модделер;

    public void Хранение()
    {
        удочка = модделер.удочка;
        poplavok = модделер.poplavok;
        СлайдерПоплавка = модделер.СлайдерПоплавка;
        Предслайдер = модделер.Предслайдер;
    }

    public void УстановитьСсылки(Удочка новаяУдочка, Poplavok новыйПоплавок, Slider новыйСлайдерПоплавка, Slider новыйПредслайдер)
    {
        удочка = новаяУдочка;
        poplavok = новыйПоплавок;
        СлайдерПоплавка = новыйСлайдерПоплавка;
        Предслайдер = новыйПредслайдер;
    }



}
