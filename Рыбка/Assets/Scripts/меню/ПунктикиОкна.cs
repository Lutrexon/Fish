using UnityEngine;
using TMPro;

public class ПунктикиОкна : MonoBehaviour
{
    public TMP_Dropdown dropdown;

    private void Start()
    {
        // Загружаем сохранённый выбор (по умолчанию 0)
        int сохранённыйРежим = PlayerPrefs.GetInt("Окна", 0);
        dropdown.value = сохранённыйРежим;
        ИзменитьОконныйРежим(сохранённыйРежим);

        dropdown.onValueChanged.AddListener(ИзменитьОконныйРежим);
    }

    public void ИзменитьОконныйРежим(int индекс)
    {
        switch (индекс)
        {
            case 0: // Fullscreen
                Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
                break;
            case 1: // Windowed
                Screen.fullScreenMode = FullScreenMode.Windowed;
                break;
            case 2: // Borderless
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                break;
        }

        // Сохраняем выбор
        PlayerPrefs.SetInt("Окна", индекс);
        PlayerPrefs.Save();
    }
}