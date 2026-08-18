using UnityEngine;

public class BoatInstantPaddleController2 : MonoBehaviour
{
    public Rigidbody rb;

    [Header("Arduino Input")]
    public ArduinoVibrationReceiver vibrationInput;


    [Header("Paddle Transforms")]
    public Transform leftFrontPaddle;   // Keypad 7
    public Transform leftBackPaddle;    // Keypad 1
    public Transform rightFrontPaddle;  // Keypad 9
    public Transform rightBackPaddle;   // Keypad 3


    [Header("Instant Paddle Strength")]
    public float forwardStrength = 2f;
    public float sideStrength = 2f;


    [Header("Speed Limit")]
    public float maxLinearSpeed = 5f;
    public float maxAngularSpeed = 2f;


    void Start()
    {
        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        if (vibrationInput == null)
        {
            vibrationInput = GetComponent<ArduinoVibrationReceiver>();
        }

        // 不允许上下移动和翻船
        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.maxAngularVelocity = maxAngularSpeed;
    }


    void Update()
    {
        while (
            vibrationInput != null &&
            vibrationInput.TryConsumeInput(out ArduinoPaddleInput input)
        )
        {
            switch (input)
            {
                case ArduinoPaddleInput.Paddle1:
                    Paddle(leftBackPaddle, 1f);
                    break;

                case ArduinoPaddleInput.Paddle3:
                    Paddle(rightBackPaddle, -1f);
                    break;

                case ArduinoPaddleInput.Paddle9:
                    Paddle(leftFrontPaddle, -1f);
                    break;

                case ArduinoPaddleInput.Paddle7:
                    Paddle(rightFrontPaddle, 1f);
                    break;
            }

            Debug.Log($"Arduino input -> {input}", this);
        }

        // 原键盘输入保留，取消注释后可恢复键盘测试：
        // if (Input.GetKeyDown(KeyCode.Keypad1))
        // {
        //     Paddle(
        //         leftBackPaddle,
        //         1f
        //     );
        // }
        // if (Input.GetKeyDown(KeyCode.Keypad3))
        // {
        //     Paddle(
        //         rightBackPaddle,
        //         -1f
        //     );
        // }
        // if (Input.GetKeyDown(KeyCode.Keypad9))
        // {
        //     Paddle(
        //         leftFrontPaddle,
        //         -1f
        //     );
        // }
        // if (Input.GetKeyDown(KeyCode.Keypad7))
        // {
        //     Paddle(
        //         rightFrontPaddle,
        //         1f
        //     );
        // }
    }


    void FixedUpdate()
    {
        LimitSpeed();
    }


    void Paddle(
        Transform paddle,
        float sideDirection
    )
    {
        if (paddle == null || rb == null)
        {
            return;
        }


        // 船的前方
        Vector3 forward =
            transform.forward * forwardStrength;


        // 左侧桨 = 往右推
        // 右侧桨 = 往左推
        Vector3 side =
            transform.right *
            sideStrength *
            sideDirection;


        Vector3 force =
            forward + side;


        force.y = 0;


        // 立即改变速度
        // 不产生持续加速度
        rb.AddForceAtPosition(
            force,
            paddle.position,
            ForceMode.VelocityChange
        );
    }


    void LimitSpeed()
    {
        // ==========================
        // 限制移动速度
        // ==========================

        Vector3 horizontalVelocity =
            new Vector3(
                rb.velocity.x,
                0,
                rb.velocity.z
            );


        if (horizontalVelocity.magnitude > maxLinearSpeed)
        {
            horizontalVelocity =
                horizontalVelocity.normalized *
                maxLinearSpeed;


            rb.velocity =
                new Vector3(
                    horizontalVelocity.x,
                    rb.velocity.y,
                    horizontalVelocity.z
                );
        }


        // ==========================
        // 限制旋转速度
        // ==========================

        Vector3 angularVelocity =
            rb.angularVelocity;


        angularVelocity.y =
            Mathf.Clamp(
                angularVelocity.y,
                -maxAngularSpeed,
                maxAngularSpeed
            );


        rb.angularVelocity =
            angularVelocity;
    }
}
