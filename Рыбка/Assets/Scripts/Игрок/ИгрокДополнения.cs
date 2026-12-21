using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ИгрокДополнения : MonoBehaviour
{
    public PlayerMovment player;
    public bool toggleCrouch = true;
    private float currentHeight, targetHeight;
    public float crouchHeight = 1f;
    public float defaultHeight = 2f;
    private float camDefaultY, camTargetY;
    public float crouchTransitionSpeed = 6f;




    void Start()
    {
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;



        camDefaultY = player.playerCamera.transform.localPosition.y;
        camTargetY = camDefaultY;
        player.currentCamY = camDefaultY; // добавили для плавной камеры

        currentHeight = targetHeight = defaultHeight;
    }

    public void HandleCrouch()
    {
        bool previousState = player.isCrouching;

        if (toggleCrouch)
        {
            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.crouchKey)) 
                player.isCrouching = !player.isCrouching;
        }
        else
        {
            player.isCrouching = Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.crouchKey);
        }

        // плавный переход высоты коллайдера
        targetHeight = player.isCrouching ? crouchHeight : defaultHeight;
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        player.cc.height = currentHeight;

        // корректируем центр CharacterController, чтобы стоять ровно
        Vector3 ccCenter = player.cc.center;
        ccCenter.y = currentHeight / 2f;
        player.cc.center = ccCenter;

        // плавная камера: смещаем относительно центра, без дерганий
        camTargetY = ccCenter.y; // теперь камера точно на половине высоты коллайдера
        player.currentCamY = Mathf.Lerp(player.currentCamY, camTargetY, Time.deltaTime * crouchTransitionSpeed);

        Vector3 camPos = player.playerCamera.transform.localPosition;
        camPos.y = player.currentCamY; // без landingOffset
        player.playerCamera.transform.localPosition = camPos;


    }
}
