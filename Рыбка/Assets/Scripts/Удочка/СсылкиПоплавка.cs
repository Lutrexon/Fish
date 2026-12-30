using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Poplavok))]
public class СсылкиПоплавка : MonoBehaviour
{
    [SerializeField] private Удочка удочка;
    [SerializeField] private Poplavok поплавок;
    [SerializeField] private Slider слайдерПоплавка;
    [SerializeField] private Slider предслайдер;

    private bool предыдущееСостояниеКлева;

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
        предыдущееСостояниеКлева = поплавок.Клев;
    }

    private void Update()
    {
        if (поплавок == null)
            return;

        if (поплавок.Клев && !предыдущееСостояниеКлева)
            Debug.Log("Поплавок: рыба клюнула.", this);

        предыдущееСостояниеКлева = поплавок.Клев;
    }

    public void СообщитьНачалоОжиданияПоклевки()
    {
        Debug.Log("Поплавок: начали ожидать поклёвку.", this);
    }
}
