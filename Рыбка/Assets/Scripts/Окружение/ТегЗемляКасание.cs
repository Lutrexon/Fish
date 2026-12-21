using UnityEngine;

public class ТегЗемляКасание : MonoBehaviour
{
    public bool земля = false;
    public bool рыба = true;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Пол"))
        {
            земля = true;
            if (!рыба)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Упала", transform.position);

            }
           
        }
    }

   
}