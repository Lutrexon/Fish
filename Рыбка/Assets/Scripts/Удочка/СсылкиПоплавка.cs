using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Poplavok))]
public class СсылкиПоплавка : MonoBehaviour
{
    [SerializeField] private Удочка удочка;
    [SerializeField] private Poplavok поплавок;
    [SerializeField] private Slider слайдерПоплавка;
    [SerializeField] private Slider предслайдер;

    public Удочка Удочка => удочка;
    public Poplavok Поплавок => поплавок;
    public Slider СлайдерПоплавка => слайдерПоплавка;
    public Slider Предслайдер => предслайдер;

    private void Start()
    {
        поплавок = GetComponent<Poplavok>();
        if (поплавок == null)
            return;

        удочка = поплавок.удочкаСсылка;
        слайдерПоплавка = поплавок.слайдер;
        предслайдер = поплавок.Предслайдер;
    }
}
