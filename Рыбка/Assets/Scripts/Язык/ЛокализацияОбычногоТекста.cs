using UnityEngine;
using TMPro;

public class ЛокализацияОбычногоТекста : MonoBehaviour
{
    [Header("Текст на разных языках")]
    [TextArea] public string русский;
    [TextArea] public string english;

    public TextMeshProUGUI текст;
    public bool текстмир;

    private void Awake()
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.инстанс.ДобавитьТекст(this);

        // 🔥 чтобы даже выключенный объект сразу имел правильный язык
        ОбновитьТекст();
        if (текстмир)
        {
            if (текст == null)
                текст = GetComponent<TextMeshProUGUI>();
        }
       
    }
    private void Start()
    {
        if (текстмир)
        {
            if (ЯзыкСистемы.инстанс != null)
            {
                ЯзыкСистемы.инстанс.ДобавитьТекст(this);
                ЯзыкСистемы.ЯзыкСменён += ОбновитьТекст;
            }

            ОбновитьТекст();
        }
    }
    private void OnEnable()
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьТекст;

        ОбновитьТекст();
    }

    private void OnDisable()
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьТекст;
    }

    private void OnDestroy()
    {
        if (ЯзыкСистемы.инстанс != null)
        {
            ЯзыкСистемы.инстанс.УдалитьТекст(this);
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьТекст;
        }
    }

    public void ОбновитьТекст()
    {
        if (ЯзыкСистемы.инстанс == null || текст == null) return;

        текст.text = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
            ? русский
            : english;
    }
}