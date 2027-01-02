using TMPro;
using UnityEngine;

public class ПунктикиГрафики : MonoBehaviour
{
    public TMP_Dropdown dropdown;

    private void Start()
    {
        if (dropdown == null)
            dropdown = GetComponent<TMP_Dropdown>();

        int сохранённыйУровень = Mathf.Clamp(PlayerPrefs.GetInt("Графика", 0), 0, 2);
        dropdown.SetValueWithoutNotify(сохранённыйУровень);
        ИзменитьГрафику(сохранённыйУровень);
        dropdown.onValueChanged.AddListener(ИзменитьГрафику);
    }

    private void ИзменитьГрафику(int индекс)
    {
        switch (индекс)
        {
            case 0:
                QualitySettings.SetQualityLevel(0, true);
                break;
            case 1:
                QualitySettings.SetQualityLevel(2, true);
                break;
            case 2:
                QualitySettings.SetQualityLevel(5, true);
                break;
        }

        PlayerPrefs.SetInt("Графика", индекс);
        PlayerPrefs.Save();

        // Отдельные параметры экрана, теней и производительности не должны
        // сбрасываться при переключении общего пресета качества.
        НастройкиВидео.ПрименитьСохранённыеНастройки();
    }
}