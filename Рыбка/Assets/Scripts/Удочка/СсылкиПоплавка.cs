using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Poplavok))]
public class СсылкиПоплавка : MonoBehaviour
{
    public Удочка Удочка { get; private set; }
    public Poplavok Поплавок { get; private set; }
    public Slider СлайдерПоплавка { get; private set; }
    public Slider Предслайдер { get; private set; }

    private void Start()
    {
        Поплавок = GetComponent<Poplavok>();
        if (Поплавок == null)
            return;

        Удочка = Поплавок.удочкаСсылка;
        СлайдерПоплавка = Поплавок.слайдер;
        Предслайдер = Поплавок.Предслайдер;
    }
}
