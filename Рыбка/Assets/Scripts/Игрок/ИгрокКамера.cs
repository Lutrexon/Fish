using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ИгрокКамера : MonoBehaviour
{
    // Глобальная блокировка вращения на время показа окна пойманной рыбы.
    // Проверяется непосредственно в обработчике ввода камеры, поэтому не зависит
    // от того, какой экземпляр ИгрокКамера был найден UI-скриптом.
    public static bool блокировкаВращенияИзОкнаУлова;

    // Escape использует тот же общий запрет вращения, но снимается отдельно
    // при повторном захвате курсора. Блокировка улова при этом не затрагивается.
    public static bool блокировкаВращенияПослеEscape;

    // Магазин блокирует только управление обзором, пока его окно открыто.
    public static bool блокировкаВращенияИзМагазина;

    public static float множительЧувствительностиМыши = 1f;

    public static void УстановитьЧувствительностьМыши(float множитель)
    {
        множительЧувствительностиМыши = Mathf.Clamp(множитель, 0.1f, 3f);
    }

    public static bool ВращениеЗаблокировано =>
        блокировкаВращенияИзОкнаУлова ||
        блокировкаВращенияПослеEscape ||
        блокировкаВращенияИзМагазина;

    public bool canMove = true;
    private float rotX = 0f;
    public float lookSpeed = 5f;
    public float lookXLimit = 66f;
    public float bobAmount = 0.2f;
    public float bobSpeed = 5f;
    public PlayerMovment player;
    public ИгрокПриземление приземление;
    private float currentLean = 0f;
    private float currentSway = 0f;
    public float leanAmount = 5f;
    public float leanSpeed = 8f;
    public float swayAmount = 1.4f;
    public float swaySmooth = 8f;
    public float tiltAmount = 3f;
    public float tiltSpeed = 8f;
  
    public void HandleCameraEffects()
    {
        // Вращение блокируется и разблокируется самим меню.
        // Это позволяет повторному Escape корректно вернуть управление камерой.

        if (!canMove || ВращениеЗаблокировано) return;

        // Rotation
        rotX += -Input.GetAxis("Mouse Y") * lookSpeed * множительЧувствительностиМыши;
        rotX = Mathf.Clamp(rotX, -lookXLimit, lookXLimit);
        float rotY = transform.eulerAngles.y + Input.GetAxis("Mouse X") * lookSpeed * множительЧувствительностиМыши;
        transform.rotation = Quaternion.Euler(0, rotY, 0);

        // Head Bob
        float speedX = Mathf.Abs(Input.GetAxis("Vertical"));
        float speedY = Mathf.Abs(Input.GetAxis("Horizontal"));
        float bobOffset = 0f;
        if (player.cc.isGrounded && (speedX > 0.1f || speedY > 0.1f))
            bobOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmount;

        // Lean & Strafe Sway
        float horizontal = Input.GetAxis("Horizontal");
        currentLean = Mathf.Lerp(currentLean, (Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.runKey) && !player.isCrouching ? -Input.GetAxis("Mouse X") * множительЧувствительностиМыши * leanAmount : 0f), Time.deltaTime * leanSpeed);
        currentSway = Mathf.Lerp(currentSway, -horizontal * swayAmount, Time.deltaTime * swaySmooth);

        // Camera Position
        Vector3 camPos = player.playerCamera.transform.localPosition;
        camPos.y = player.currentCamY + приземление.приземлениеY; // добавляем офсет при приземлении
        player.playerCamera.transform.localPosition = camPos;



        // Final Rotation
        Quaternion finalRot = Quaternion.Euler(rotX, 0, 0);             // look pitch
        finalRot *= Quaternion.Euler(0, -Input.GetAxis("Mouse X") * множительЧувствительностиМыши * tiltAmount, 0); // tilt
        finalRot *= Quaternion.Euler(0, 0, currentSway);               // strafe sway
        finalRot *= Quaternion.Euler(0, 0, currentLean);               // turn lean

        player.playerCamera.transform.localRotation = Quaternion.Lerp(player.playerCamera.transform.localRotation, finalRot, Time.deltaTime * swaySmooth);
    }
}
