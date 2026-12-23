using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio; // <- обязательно

public class ЗвуковойЭфект : MonoBehaviour
{
    public static ЗвуковойЭфект Instance;

    [SerializeField] private БиблиотекаЗвуков библиотека;
    [SerializeField] private AudioSource ЗвуковойСурс;
    [SerializeField] private AudioSource юай;

    [Header("Микшер для звуковых эффектов")]
    [SerializeField] private AudioMixerGroup группаЭффектов; // <-- вот она
    [SerializeField] private AudioMixerGroup группаЭффектов2; // <-- вот она

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ПроигратьЗвук3Д(AudioClip clip, Vector3 pos)
    {
        if (clip == null) return;

        GameObject go = new GameObject("3D Sound");
        go.transform.position = pos;

        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.spatialBlend = 1f; // 3D
        src.outputAudioMixerGroup = группаЭффектов;

        src.Play();
        Destroy(go, clip.length);
    }

    public void ПроигратьЗвук3Д(string soundName, Vector3 pos)
    {
        ПроигратьЗвук3Д(библиотека.ПолучитьЗвук(soundName), pos);
    }

    public void ПроигратьЗвук2Д(string soundName)
    {
        if (библиотека == null || юай == null)
        {
            Debug.LogWarning($"Не удалось проиграть 2D-звук '{soundName}': библиотека или AudioSource не назначены.");
            return;
        }

        AudioClip clip = библиотека.ПолучитьЗвук(soundName);
        if (clip == null)
        {
            Debug.LogWarning($"В библиотеке не найден звук '{soundName}'.");
            return;
        }

        // UI-звуки всегда проигрываем без 3D-позиционирования и эффекта Доплера.
        юай.spatialBlend = 0f;
        юай.dopplerLevel = 0f;

        if (группаЭффектов2 != null)
            юай.outputAudioMixerGroup = группаЭффектов2;

        юай.PlayOneShot(clip);
    }
}