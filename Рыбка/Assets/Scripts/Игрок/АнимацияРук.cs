using UnityEngine;
using System.Collections;

public class АнимацияРук : MonoBehaviour
{
    public Animator rightHand;
    public Animator leftHand;
    public PlayerMovment player;

    private float crossFadeTime = 0.2f;

    private bool isShiftRunning = false;
    private float normalSpeed = 1f;
    private float runUpSpeed = 2f;

    private bool wasJumping = false;      // начали прыжок
    private bool wasFalling = false;      // начали падать
    private float landingTimer = 0f;
    private float landingDelay = 0.15f;   // задержка перед idle
    private bool праваяВСостоянииПульса = false;
    public Пульс пульс;
    public bool праваяЗанята;

    [System.Obsolete]
    void Start()
    {
        rightHand.keepAnimatorControllerStateOnDisable = true;
        leftHand.keepAnimatorControllerStateOnDisable = true;
    }
    void Update()
    {
        if(пульс.cмотрюНаПульс)
        {
            праваяЗанята = true;
            CrossFade(rightHand, "idle");
           
        }
        else
        {
            праваяЗанята = false;
        }
        if (player == null) return;

        // --- Прыжок вверх ---
        if (!player.isGrounded && !player.isJumping)
        {
            ResetRunSpeed();
            if (!праваяЗанята)
            {
                CrossFade2(rightHand, "height");
            }
            
            CrossFade2(leftHand, "height2");
            return;
        }


        // --- Падение ---
        if (!player.isGrounded && !player.isJumping && player.move.y < 0)
        {
            if (!wasFalling)
            {
                wasFalling = true;
              


                if (!праваяЗанята)
                {
                    CrossFade2(rightHand, "fall");
                }

                CrossFade(leftHand, "fall2");
            }
            return;
        }

        // --- Приземление после прыжка/падения ---
        if (player.isGrounded && (wasJumping || wasFalling))
        {
            landingTimer += Time.deltaTime;
            if (landingTimer >= landingDelay)
            {
                wasJumping = false;
                wasFalling = false;
                landingTimer = 0f;
                


                if (!праваяЗанята)
                {
                    CrossFade(rightHand, "idle");
                }

                CrossFade(leftHand, "idle2");
            }
            return;
        }

        // --- IDLE ---
        if (player.isGrounded && player.speedMagnitude < 0.1f)
        {
            ResetRunSpeed();
          

            if (!праваяЗанята)
            {
                CrossFade(rightHand, "idle");
            }

            CrossFade(leftHand, "idle2");
            return;
        }

        // --- RUN с Shift → ускоренный ---
        if (player.isGrounded && player.isRunning)
        {
            isShiftRunning = true;
            SetRunSpeed(runUpSpeed);
         


            if (!праваяЗанята)
            {
                CrossFade2(rightHand, "run");
            }


            CrossFade2(leftHand, "run2");
            return;
        }

        // --- обычный RUN (без Shift) ---
        if (player.isGrounded && player.speedMagnitude > 0.1f && !player.isCrouching && !player.isRunning)
        {
            if (isShiftRunning)
            {
                isShiftRunning = false;
                SetRunSpeed(normalSpeed);
            }
           


            if (!праваяЗанята)
            {
                CrossFade2(rightHand, "run");
            }

            CrossFade2(leftHand, "run2");
            return;
        }
    }

    void SetRunSpeed(float speed)
    {
        rightHand.speed = speed;
        leftHand.speed = speed;
    }

    void ResetRunSpeed()
    {
        SetRunSpeed(normalSpeed);
        isShiftRunning = false;
    }

    void CrossFade(Animator anim, string state)
    {
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(state))
            anim.CrossFade(state, crossFadeTime);
    }

    void CrossFade2(Animator anim, string state)
    {
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(state))
            anim.CrossFade(state, 0);
    }
}