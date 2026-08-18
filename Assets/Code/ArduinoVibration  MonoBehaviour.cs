using UnityEngine;

public class BoatController : MonoBehaviour
{
    public Rigidbody rb;

    public float paddleForce = 20f;

    public Transform leftFrontPaddle;   // 7
    public Transform leftBackPaddle;    // 1
    public Transform rightFrontPaddle;  // 9
    public Transform rightBackPaddle;   // 3


    void Start()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        // 锁定上下和翻转
        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;
    }


    void FixedUpdate()
    {
        if (Input.GetKey(KeyCode.Keypad7))
        {
            Push(leftFrontPaddle, true);
        }


        if (Input.GetKey(KeyCode.Keypad1))
        {
            Push(leftBackPaddle, true);
        }


        if (Input.GetKey(KeyCode.Keypad9))
        {
            Push(rightFrontPaddle, false);
        }


        if (Input.GetKey(KeyCode.Keypad3))
        {
            Push(rightBackPaddle, false);
        }
    }



    void Push(Transform paddle, bool leftSide)
    {
        if (paddle == null)
            return;


        Vector3 direction;


        if (leftSide)
        {
            // 左边桨：右前方向
            direction = transform.right + transform.forward;
        }
        else
        {
            // 右边桨：左前方向
            direction = -transform.right + transform.forward;
        }


        direction.y = 0;
        direction.Normalize();


        rb.AddForceAtPosition(
            direction * paddleForce,
            paddle.position,
            ForceMode.Force
        );
    }
}