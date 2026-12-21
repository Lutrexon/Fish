using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class МузыкальныйМенеджер : MonoBehaviour
{
    public static МузыкальныйМенеджер Instance;

    [SerializeField]
    private БиблеотекаМузыки библеотекаМузыки;
    [SerializeField]
    private AudioSource musicSource;
    private void Awake()
    {
        if (Instance != null)
        {

            Destroy(gameObject);

        }
        else
        {

            Instance = this;

            DontDestroyOnLoad(gameObject);
        }
    }

    IEnumerator AnimateMusicCrossfade(AudioClip nextTrack, float fadeDuration = 0.5f)
    {
        float percent = 0;
        while (percent < 1)
        {
            percent += Time.deltaTime * 1 / fadeDuration;
            musicSource.volume = Mathf.Lerp(1f, 0, percent);
            yield return null;


        }


        musicSource.clip = nextTrack;
        musicSource.Play();

        percent = 0;
        while(percent < 1)
        {
            percent += Time.deltaTime * 1 / fadeDuration;
            musicSource.volume = Mathf.Lerp(0, 1f, percent);
            yield return null;


        }



    }
    public void Музыка(string trackname, float fadeDuration = 0.5f)
    {
        // Если null — сразу OFF без уважения
        if (trackname == null)
        {
            StopAllCoroutines();
            musicSource.Stop();
            musicSource.clip = null;
            return;
        }

        AudioClip nextClip = библеотекаМузыки.GetClipFromName(trackname);

        if (musicSource.clip == nextClip && musicSource.isPlaying)
            return;

        StartCoroutine(AnimateMusicCrossfade(nextClip, fadeDuration));
    }
}
