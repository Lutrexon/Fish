using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ИгрокФов : MonoBehaviour
{
    [Header("Speed FOV")]
    public float baseFOV = 60f;
    public float sprintFOV = 85f;
    public float fovSpeed = 6f;
    public PlayerMovment player;
  

  
    public void HandleFOV()
    {
        bool running = Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.runKey) && !player.isCrouching;
        float targetFOV = running ? sprintFOV : baseFOV;
        player.playerCamera.fieldOfView = Mathf.Lerp(player.playerCamera.fieldOfView, targetFOV, Time.deltaTime * fovSpeed);
    }
}
