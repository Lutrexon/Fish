using TMPro;
using UnityEngine;

public class ПунктикиГрафики : MonoBehaviour
{
    public TMP_Dropdown dropdown;

    private void Start()
    {
        // Загружаем сохранённый выбор (по умолчанию 0)
        int сохранённыйУровень = PlayerPrefs.GetInt("Графика", 0);
        dropdown.value = сохранённыйУровень;
        ИзменитьГрафику(сохранённыйУровень);

        dropdown.onValueChanged.AddListener(ИзменитьГрафику);
    }

    void ИзменитьГрафику(int индекс)
    {
        switch (индекс)
        {
            case 0:
                QualitySettings.SetQualityLevel(0, true); // Very Low
                QualitySettings.vSyncCount = 0;
                QualitySettings.antiAliasing = 0;
                QualitySettings.shadows = ShadowQuality.Disable;
             
                Camera.main.farClipPlane = 500f;
                break;
            case 1:
                QualitySettings.SetQualityLevel(2, true); // Medium
                QualitySettings.vSyncCount = 1;
                QualitySettings.antiAliasing = 4;
               
                QualitySettings.shadows = ShadowQuality.HardOnly;
                Camera.main.farClipPlane = 1000f;
                break;
            case 2:
                QualitySettings.SetQualityLevel(5, true); // Ultra
                QualitySettings.antiAliasing = 8;
                QualitySettings.shadows = ShadowQuality.All;
               
                Camera.main.farClipPlane = 2000f;
                break;
        }

        // Сохраняем выбор
        PlayerPrefs.SetInt("Графика", индекс);
        PlayerPrefs.Save();

      
    }
}