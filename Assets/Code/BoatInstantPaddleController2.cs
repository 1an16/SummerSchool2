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
    public float maxAngularSpeed = 5f;


    [Header("碰撞倾斜")]
    [Tooltip("碰撞时船身倾斜的力度，值越大倾斜越明显。")]
    public float collisionTiltStrength = 5f;

    [Tooltip("倾斜力矩上限，防止剧烈碰撞导致过度旋转。")]
    public float maxTiltTorque = 8f;

    [Tooltip("仅对此 Tag 的物体产生倾斜反应；留空则对所有碰撞生效。")]
    public string obstacleTag = "";


    [Header("碰撞反馈")]
    [Tooltip("碰撞水花粒子预制体；留空则自动生成简易水花。")]
    public ParticleSystem splashPrefab;

    [Tooltip("碰撞音效；留空则不播放。")]
    public AudioClip collisionSound;

    [Tooltip("触发反馈的最小撞击速度。")]
    public float minFeedbackImpact = 1f;

    [Tooltip("音效最大音量。")]
    [Range(0f, 1f)]
    public float collisionSoundVolume = 0.8f;


    private AudioSource audioSource;
    private ParticleSystem defaultSplash;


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

        // 浮力系统接管 Y 轴位移和 X/Z 轴旋转
        rb.constraints = RigidbodyConstraints.None;

        rb.maxAngularVelocity = maxAngularSpeed;

        // 音频源（复用或自动添加）
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && collisionSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // 无预制体时自动创建简易水花粒子
        if (splashPrefab == null)
        {
            defaultSplash = CreateDefaultSplash();
        }
    }


    void Update()
    {
        /*while (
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
        }*/

        // 原键盘输入保留，取消注释后可恢复键盘测试：
        if (Input.GetKeyDown(KeyCode.Keypad1))
         {
             Paddle(
                 leftBackPaddle,
                 1f
             );
         }
         if (Input.GetKeyDown(KeyCode.Keypad3))
         {
             Paddle(
                 rightBackPaddle,
                 -1f
             );
         }
         if (Input.GetKeyDown(KeyCode.Keypad9))
         {
             Paddle(
                 leftFrontPaddle,
                 -1f
             );
         }
         if (Input.GetKeyDown(KeyCode.Keypad7))
         {
             Paddle(
                 rightFrontPaddle,
                 1f
             );
         }
    }


    void FixedUpdate()
    {
        LimitSpeed();
    }


    void OnCollisionEnter(Collision collision)
    {
        if (rb == null)
        {
            return;
        }

        // 按 Tag 过滤（留空则对所有碰撞生效）
        if (!string.IsNullOrEmpty(obstacleTag) &&
            collision.gameObject.tag != obstacleTag)
        {
            return;
        }

        float impact = collision.relativeVelocity.magnitude;
        if (impact < 0.1f)
        {
            return;
        }

        // 求所有接触点的平均法线
        Vector3 avgNormal = Vector3.zero;
        foreach (ContactPoint cp in collision.contacts)
        {
            avgNormal += cp.normal;
        }
        avgNormal.Normalize();

        // 将法线转换到船的本地坐标系
        Vector3 localNormal =
            transform.InverseTransformDirection(avgNormal);

        // 根据撞击方向施加倾斜力矩：
        // 侧面撞击 → roll（横摇），正面/背面撞击 → pitch（纵摇）
        Vector3 localTorque = new Vector3(
            -localNormal.z * collisionTiltStrength * impact,
            0f,
            -localNormal.x * collisionTiltStrength * impact
        );

        localTorque =
            Vector3.ClampMagnitude(localTorque, maxTiltTorque);

        rb.AddRelativeTorque(localTorque, ForceMode.Impulse);

        // —— 碰撞反馈：水花 + 音效 ——
        if (impact >= minFeedbackImpact)
        {
            Vector3 contactPoint = collision.contacts[0].point;
            SpawnSplash(contactPoint, avgNormal, impact);
            PlayCollisionSound(impact);
        }
    }


    /// <summary>
    /// 在碰撞接触点生成水花粒子并播放。
    /// </summary>
    void SpawnSplash(
        Vector3 position,
        Vector3 normal,
        float impact)
    {
        ParticleSystem prefab = splashPrefab != null
            ? splashPrefab
            : defaultSplash;

        if (prefab == null)
        {
            return;
        }

        ParticleSystem splash = Instantiate(
            prefab,
            position,
            Quaternion.LookRotation(normal)
        );

        // 粒子数随撞击力度变化
        var main = splash.main;
        main.maxParticles =
            Mathf.RoundToInt(
                Mathf.Clamp(impact * 10f, 5f, 50f)
            );

        splash.Play();

        // 粒子系统结束后自动销毁
        Destroy(
            splash.gameObject,
            main.startLifetimeMultiplier + 0.5f
        );
    }


    /// <summary>
    /// 播放碰撞音效，音量随撞击力度变化。
    /// </summary>
    void PlayCollisionSound(float impact)
    {
        if (collisionSound == null || audioSource == null)
        {
            return;
        }

        float volume = Mathf.Clamp(
            impact / 10f,
            0.1f,
            collisionSoundVolume
        );

        audioSource.PlayOneShot(collisionSound, volume);
    }


    /// <summary>
    /// 用代码创建一个简易水花粒子系统，无需外部资源。
    /// </summary>
    ParticleSystem CreateDefaultSplash()
    {
        GameObject obj = new GameObject("Boat_Splash");
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;

        main.startColor = new Color(0.5f, 0.8f, 1f, 0.8f);
        main.startSize = 0.08f;
        main.startSpeed = 2f;
        main.startLifetime = 0.6f;
        main.maxParticles = 30;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.5f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.burstCount = 1;
        emission.SetBurst(0,
            new ParticleSystem.Burst(0f, 30)
        );

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.1f;

        // 水花不可见时停止播放以节省性能
        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = new Material(Shader.Find("Sprites/Default"));

        ps.Stop();
        obj.SetActive(false);

        return ps;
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
