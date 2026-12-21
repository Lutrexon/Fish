using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class МенюИгрыКнопки : MonoBehaviour
{
    // Метод для выхода из игры
    public void ВыйтиИзИгры()
    {
#if UNITY_EDITOR
        // Выходим из Play Mode в редакторе
        EditorApplication.isPlaying = false;
#else
        // Выходим из билд-версии
        Application.Quit();
#endif
    }
}