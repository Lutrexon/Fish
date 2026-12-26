using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ТаскПрыжков : MonoBehaviour
{

    public СистемаМастера система;
    public ТаскНаправлений таск;
    public int нужноеКолВоПрыжков = 2;

    private void Awake() { нужноеКолВоПрыжков = 2; }
    private void OnValidate() { нужноеКолВоПрыжков = 2; }
    public int сделаноПрыжков = 0;

    public void ШтрафПоВремени()
    {
        float новаяЦель12 = Mathf.Clamp01(система.СлайдерПоплавка.value - система.штрафПровала);
        StopCoroutine("АнимироватьПоплавок");
        StartCoroutine(система.masterTask.АнимироватьПоплавок(новаяЦель12));

        float новаяЦель22 = Mathf.Clamp01(система.СлайдерПоплавка2.value - система.штрафПровала);
        StopCoroutine("АнимироватьПоплавок2");
        StartCoroutine(система.masterTask.АнимироватьПоплавок2(новаяЦель22));

        float новаяЦель = Mathf.Clamp01(система.Предслайдер.value - система.штрафПровала);
        StopCoroutine("АнимироватьШтрафПредслайдер");
        StartCoroutine(система.masterTask.АнимироватьШтрафПредслайдер(новаяЦель));

        float новаяЦель2 = Mathf.Clamp01(система.Предслайдер2.value - система.штрафПровала);
        StopCoroutine("АнимироватьШтрафПредслайдер2");
        StartCoroutine(система.masterTask.АнимироватьШтрафПредслайдер2(новаяЦель2));

        Debug.Log("❌ Не успел вовремя! Минус штраф.");
    }

    public void ЗаданиеПрыжок()
    {

        if (таск.playerM.justJumped)
        {
            сделаноПрыжков++;
            таск.playerM.justJumped = false;

            Debug.Log($"Прыжок {сделаноПрыжков}/{нужноеКолВоПрыжков}");

            if (сделаноПрыжков >= Mathf.Max(1, нужноеКолВоПрыжков))
            {
                система.УспехЗадания();
                система.НовоеЗадание();
                return;
            }
        }

        // если время вышло — штрафуем
        система.таймерЗадания -= Time.deltaTime;
        if (система.таймерЗадания <= 0)
        {
            система.таскП.ШтрафПоВремени();
            система.НовоеЗадание();
        }
    }
}
