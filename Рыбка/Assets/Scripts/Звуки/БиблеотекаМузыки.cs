using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public struct МузыкальныйТрек
{
    public string имяТрека;
    public AudioClip clip;

}
public class БиблеотекаМузыки : MonoBehaviour
{
    public МузыкальныйТрек[] треки;

    public AudioClip GetClipFromName(string имяТрека)
    {
        foreach(var track in треки)
        {

            if(track.имяТрека == имяТрека)
            {

                return track.clip;
            }
        }

        return null;
    }


}
