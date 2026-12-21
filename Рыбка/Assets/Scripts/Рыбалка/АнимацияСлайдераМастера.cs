using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class АнимацияСлайдераМастера : MonoBehaviour
{
    public СистемаМастера мастера;
   public void ОбновитьАнимацию()
    {
        ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Поражение");

        float новаяЦель12 = Mathf.Clamp01(мастера.СлайдерПоплавка.value - мастера.штрафПровала);
        StopCoroutine("АнимироватьПоплавок");
        StartCoroutine(мастера.masterTask.АнимироватьПоплавок(новаяЦель12));

        float новаяЦель22 = Mathf.Clamp01(мастера.СлайдерПоплавка2.value - мастера.штрафПровала);
        StopCoroutine("АнимироватьПоплавок2");
        StartCoroutine(мастера.masterTask.АнимироватьПоплавок2(новаяЦель22));

        // 2) Предслайдер — плавно, но с задержкой
        float новаяЦель = Mathf.Clamp01(мастера.Предслайдер.value - мастера.штрафПровала);
        StopCoroutine("АнимироватьШтрафПредслайдер");
        StartCoroutine(мастера.masterTask.АнимироватьШтрафПредслайдер(новаяЦель));

        float новаяЦель2 = Mathf.Clamp01(мастера.Предслайдер2.value - мастера.штрафПровала);
        StopCoroutine("АнимироватьШтрафПредслайдер2");
        StartCoroutine(мастера.masterTask.АнимироватьШтрафПредслайдер2(новаяЦель2));



        Debug.Log("❌ Не успел вовремя! Минус штраф.");

        if (мастера.СлайдерПоплавка.value <= 0f)
        {
            мастера.активна = false;
            return;
        }

        мастера.НовоеЗадание();




    }
}
