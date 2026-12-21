using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ЭлементМагазина : MonoBehaviour
{
    public Предмет предмет;
 

    public ЭлементМагазина(Предмет предмет, int количество)
    {
        this.предмет = предмет;
     
    }
}
