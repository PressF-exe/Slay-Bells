using UnityEngine;

public class HandsAnimator : MonoBehaviour
{
    public Animator leftHandAnimator;
    public Animator rightHandAnimator;

    void Update()
    {
        // Движение только по WASD (стрелки заняты инвентарём)
        float h = 0f;
        float v = 0f;

        if (Input.GetKey(KeyCode.A)) h = -1f;
        if (Input.GetKey(KeyCode.D)) h = 1f;
        if (Input.GetKey(KeyCode.W)) v = 1f;
        if (Input.GetKey(KeyCode.S)) v = -1f;

        bool isMoving = Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f;

        if (leftHandAnimator != null)
            leftHandAnimator.SetBool("IsWalking", isMoving);

        if (rightHandAnimator != null)
            rightHandAnimator.SetBool("IsWalking", isMoving);
    }

    public void PlayRightTake()
    {
        if (rightHandAnimator != null)
        {
            rightHandAnimator.ResetTrigger("Take");
            rightHandAnimator.SetTrigger("Take");
        }
    }

    public void PlayLeftTake()
    {
        if (leftHandAnimator != null)
        {
            leftHandAnimator.ResetTrigger("Take");
            leftHandAnimator.SetTrigger("Take");
        }
    }
}