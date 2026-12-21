using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class РежимИгры : MonoBehaviour
{

    public enum GameMode { ОбычнаяИгра, Обучение }
    public GameMode режим = GameMode.ОбычнаяИгра;

    [Header("UI Прогресса")]
    public Slider слайдерЗагрузки;
    public TMP_Text текстПрогресса;
    public Image заливкаСлайдера;

    [Header("Цвета загрузки")]
    public Color стартовыйЦвет = new Color(0.2f, 0.6f, 1f);
    public Color конечныйЦвет = new Color(0.2f, 1f, 0.6f);

    float отображаемыйПрогресс = 0f;

    private void Start()
    {
        if (слайдерЗагрузки != null) слайдерЗагрузки.gameObject.SetActive(false);
        if (текстПрогресса != null) текстПрогресса.gameObject.SetActive(false);
    }

    private void Awake()
    {
        
        

        SceneManager.sceneLoaded += OnSceneLoaded;

        if (слайдерЗагрузки != null) слайдерЗагрузки.gameObject.SetActive(false);
        if (текстПрогресса != null) текстПрогресса.gameObject.SetActive(false);
    }

    public void ЗапускОбычнойИгры(string сцена)
    {
        режим = GameMode.ОбычнаяИгра;
        StartCoroutine(ЗагрузитьСценуСПрогрессом(сцена));
    }



    private void OnSceneLoaded(Scene сцена, LoadSceneMode mode)
    {
        GameObject телепортObj = GameObject.Find("Телепорт");
        if (телепортObj == null) return;

        ТелепортОтВылетов t = телепортObj.GetComponent<ТелепортОтВылетов>();
        if (t == null) return;

        if (режим == GameMode.ОбычнаяИгра)
            t.ОбычнаяИгра();
        else
            t.Обучение();
    }

    private IEnumerator ЗагрузитьСценуСПрогрессом(string имяСцены)
    {
        слайдерЗагрузки.gameObject.SetActive(true);
        текстПрогресса.gameObject.SetActive(true);

        отображаемыйПрогресс = 0f;

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(имяСцены);
        asyncLoad.allowSceneActivation = false;

        while (!asyncLoad.isDone)
        {
            float реальныйПрогресс = Mathf.Clamp01(asyncLoad.progress / 0.9f);

            // плавное движение
            отображаемыйПрогресс = Mathf.MoveTowards(
                отображаемыйПрогресс,
                реальныйПрогресс,
                Time.deltaTime * 0.6f
            );

            // обновляем UI
            слайдерЗагрузки.value = отображаемыйПрогресс;

            int проценты = Mathf.RoundToInt(отображаемыйПрогресс * 100);
            текстПрогресса.text = проценты + "%";

            // градиент цвета
            if (заливкаСлайдера != null)
                заливкаСлайдера.color = Color.Lerp(стартовыйЦвет, конечныйЦвет, отображаемыйПрогресс);

            // пульсация текста
            float пульс = 1f + Mathf.Sin(Time.time * 4f) * 0.05f;
            текстПрогресса.transform.localScale = new Vector3(пульс, пульс, 1);

            if (asyncLoad.progress >= 0.9f && отображаемыйПрогресс >= 0.999f)
            {
                текстПрогресса.text = "100%";
                asyncLoad.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}