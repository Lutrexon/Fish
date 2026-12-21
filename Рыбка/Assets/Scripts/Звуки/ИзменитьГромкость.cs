using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;

public class ИзменитьГромкость : MonoBehaviour
{
    public static ИзменитьГромкость Instance { get; private set; }

    public AudioMixer mixer;

    // Текущие значения громкости
    public float МузыкаЗначение { get; private set; }
    public float ЗвукиЗначение { get; private set; }
    public float UiЗначение { get; private set; }
    public float ПогодаЗначение { get; private set; }

    // Событие для оповещения подписчиков
    public event Action<float, float, float,float> OnVolumeChanged;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        LoadVolume();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += WhenSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= WhenSceneLoaded;
    }

    void WhenSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // После загрузки сцены просто уведомляем подписчиков
        NotifyVolumeChanged();
    }

    // Обновление громкости
    public void ОбновитьГромкостьМузыки(float volume)
    {
        МузыкаЗначение = volume;
        mixer.SetFloat("Музыка", volume);
        PlayerPrefs.SetFloat("Музыка", volume);
        NotifyVolumeChanged();
    }

    public void ОбновитьГромкостьЗвуков(float volume)
    {
        ЗвукиЗначение = volume;
        mixer.SetFloat("Эффекты", volume);
        PlayerPrefs.SetFloat("Эффекты", volume);
        NotifyVolumeChanged();
    }

    public void ОбновитьГромкостьЮай(float volume)
    {
        UiЗначение = volume;
        mixer.SetFloat("Юай", volume);
        PlayerPrefs.SetFloat("Юай", volume);
        NotifyVolumeChanged();
    }

    public void ОбновитьГромкостьПогоды(float volume)
    {
        ПогодаЗначение = volume;
        mixer.SetFloat("Погода", volume);
        PlayerPrefs.SetFloat("Погода", volume);
        NotifyVolumeChanged();
    }

    private void NotifyVolumeChanged()
    {
        OnVolumeChanged?.Invoke(МузыкаЗначение, ЗвукиЗначение, UiЗначение, ПогодаЗначение);
    }

    public void SaveVolume()
    {
        PlayerPrefs.SetFloat("Музыка", МузыкаЗначение);
        PlayerPrefs.SetFloat("Эффекты", ЗвукиЗначение);
        PlayerPrefs.SetFloat("Юай", UiЗначение);
        PlayerPrefs.SetFloat("Погода", ПогодаЗначение);
        PlayerPrefs.Save();
    }

    public void LoadVolume()
    {
        МузыкаЗначение = PlayerPrefs.GetFloat("Музыка", 0.75f);
        ЗвукиЗначение = PlayerPrefs.GetFloat("Эффекты", 0.75f);
        UiЗначение = PlayerPrefs.GetFloat("Юай", 0.75f);
        ПогодаЗначение = PlayerPrefs.GetFloat("Погода", 0.75f);

        mixer.SetFloat("Музыка", МузыкаЗначение);
        mixer.SetFloat("Эффекты", ЗвукиЗначение);
        mixer.SetFloat("Юай", UiЗначение);
        mixer.SetFloat("Погода", ПогодаЗначение);

        NotifyVolumeChanged();
    }
}