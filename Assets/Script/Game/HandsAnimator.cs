using UnityEngine;

public class HandsAnimator : MonoBehaviour
{
    public Animator leftHandAnimator;
    public Animator rightHandAnimator;

    void Update()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        bool isMoving = Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f;

        leftHandAnimator.SetBool("IsWalking", isMoving);
        rightHandAnimator.SetBool("IsWalking", isMoving);

        if (Input.GetKeyDown(KeyCode.E))
        {
            leftHandAnimator.SetTrigger("Take");
            rightHandAnimator.SetTrigger("Take");
        }
    }
}