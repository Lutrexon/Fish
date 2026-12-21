using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ЗвуковойЭффект : MonoBehaviour
{
    public string Эффект;


    private void OnEnable()
    {
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д(Эффект, transform.position);

    }
}
