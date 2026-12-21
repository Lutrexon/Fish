using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ПереключениеСцены : MonoBehaviour
{
    public string SampleScene;

    public void ПерейтиНаСцену()
    {
      
        SceneManager.LoadScene(SampleScene);
    }
    public void ПерейтиНаСледующуюСцену()
    {
        int текущий = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(текущий + 1);
    }
}