using UnityEngine;

public class РыбаМертва : MonoBehaviour
{
    private МобЗдоровье здоровье;
    public bool ужеСделали = false;
    

    void Start()
    {
        здоровье = GetComponent<МобЗдоровье>();
    }

    void Update()
    {
        if (!ужеСделали && здоровье.мертв)
        {
            // Меняем тег и слой у самой рыбы
            SetTagAndLayerRecursively(gameObject, "Предмет", LayerMask.NameToLayer("Предмет"));

            ужеСделали = true;
        }
    }

    void SetTagAndLayerRecursively(GameObject obj, string тег, int слой)
    {
        obj.tag = тег;
        obj.layer = слой;

        foreach (Transform child in obj.transform)
        {
            SetTagAndLayerRecursively(child.gameObject, тег, слой);
        }
    }
}