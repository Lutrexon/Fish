using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public List<MonoBehaviour> системы;





    public void SaveAll()
    {
        foreach (var s in системы)
        {
            if (s is ISaveable saveable)
                saveable.Save();
        }
    }

    public void LoadAll()
    {
        foreach (var s in системы)
            if (s is ISaveable saveable)
                saveable.Load();
    }
}