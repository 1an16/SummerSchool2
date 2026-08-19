using UnityEngine;

public class BoatRippleEffect : MonoBehaviour
{
    [Header("水面设置")]
    [Tooltip("水面高度（世界坐标 Y），应与 BuoyancyObject 的 waterLevel 一致。")]
    public float waterLevel = 0f;

    [Tooltip("船头相对中心的局部 Z 偏移（前进方向为 +Z）。")]
    public float bowOffset = 0.5f;

    [Tooltip("船尾相对中心的局部 Z 偏移。")]
    public float sternOffset = -0.5f;

    [Tooltip("船体半宽。")]
    public float hullHalfWidth = 0.4f;


    [Header("通用参数")]
    [Tooltip("触发效果的最小移动速度。")]
    public float minSpeed = 0.3f;

    [Tooltip("效果强度参考速度，超过此值趋于饱和。")]
    public float refSpeed = 3f;


    // ==================================================
    //  第一层：船舷挤压波
    // ==================================================

    [Header("第一层：船舷挤压波")]
    [Tooltip("船舷浪颜色。")]
    public Color hullWaveColor = new Color(1f, 1f, 1f, 0.85f);

    [Tooltip("船舷浪粒子数上限。")]
    public int hullWaveMaxParticles = 300;

    [Tooltip("船舷浪寿命（秒），短寿命使其紧贴船体。")]
    public float hullWaveLifetime = 0.4f;

    [Tooltip("船头处浪的大小。")]
    public float hullWaveBowSize = 0.35f;

    [Tooltip("船尾处浪的大小。")]
    public float hullWaveSternSize = 0.08f;

    [Tooltip("沿船舷发射段数，越多越连续。")]
    public int hullWaveSegments = 8;

    [Tooltip("发射间隔（秒）。")]
    public float hullWaveInterval = 0.02f;

    [Tooltip("浪花向外溅出速度。")]
    public float hullWaveOutwardSpeed = 0.3f;


    // ==================================================
    //  第二层：凯尔文 V 形船行波
    // ==================================================

    [Header("第二层：凯尔文 V 形船行波")]
    [Tooltip("凯尔文波纹颜色（低透明度，无白沫）。")]
    public Color kelvinColor = new Color(1f, 1f, 1f, 0.22f);

    [Tooltip("凯尔文波纹粒子数上限。")]
    public int kelvinMaxParticles = 500;

    [Tooltip("凯尔文波纹寿命（秒）。")]
    public float kelvinLifetime = 6f;

    [Tooltip("发射基础间隔（秒），随速度缩短。")]
    public float kelvinInterval = 0.1f;

    [Tooltip("V 形半角（度），经典凯尔文角约 19.5°。")]
    [Range(10f, 45f)]
    public float kelvinHalfAngle = 19.5f;

    [Tooltip("波纹基础大小。")]
    public float kelvinBaseSize = 0.5f;


    // ==================================================
    //  第三层：船尾湍流
    // ==================================================

    [Header("第三层：船尾湍流")]
    [Tooltip("船尾泡沫颜色。")]
    public Color sternFoamColor = new Color(1f, 1f, 1f, 0.65f);

    [Tooltip("船尾湍流粒子数上限。")]
    public int sternMaxParticles = 250;

    [Tooltip("船尾湍流寿命（秒）。")]
    public float sternLifetime = 2.5f;

    [Tooltip("发射基础间隔（秒），随速度缩短。")]
    public float sternInterval = 0.05f;

    [Tooltip("湍流扩散范围（米）。")]
    public float sternSpread = 0.5f;

    [Tooltip("湍流随机速度。")]
    public float sternRandomSpeed = 0.5f;

    [Tooltip("船尾泡沫粒子大小。")]
    public float sternParticleSize = 0.12f;


    // ==================================================
    //  第四层：远距离余波
    // ==================================================

    [Header("第四层：远距离余波")]
    [Tooltip("余波颜色（极低透明度，仅光影晃动）。")]
    public Color distantColor = new Color(1f, 1f, 1f, 0.08f);

    [Tooltip("余波粒子数上限。")]
    public int distantMaxParticles = 200;

    [Tooltip("余波寿命（秒）。")]
    public float distantLifetime = 10f;

    [Tooltip("发射基础间隔（秒）。")]
    public float distantInterval = 0.25f;

    [Tooltip("余波最大扩散大小。")]
    public float distantMaxSize = 4f;


    // ==================================================
    //  运行时字段
    // ==================================================

    private Rigidbody rb;
    private float hullWaveTimer;
    private float kelvinTimer;
    private float sternTimer;
    private float distantTimer;

    private ParticleSystem hullWavePS;
    private ParticleSystem kelvinPS;
    private ParticleSystem sternPS;
    private ParticleSystem distantPS;

    private Material foamMaterial;
    private Material ringMaterial;


    void Start()
    {
        rb = GetComponent<Rigidbody>();

        foamMaterial = CreateFoamMaterial();
        ringMaterial = CreateRingMaterial();

        hullWavePS = CreateHullWaveSystem();
        kelvinPS = CreateKelvinSystem();
        sternPS = CreateSternSystem();
        distantPS = CreateDistantSystem();
    }


    void Update()
    {
        if (rb == null)
        {
            return;
        }

        Vector3 horizontalVel = new Vector3(
            rb.velocity.x,
            0f,
            rb.velocity.z
        );

        float speed = horizontalVel.magnitude;

        if (speed < minSpeed)
        {
            return;
        }

        float speedT = Mathf.Clamp01(speed / refSpeed);
        float speedFactor = Mathf.Clamp(speed, 0.5f, 5f);

        // —— 第一层：船舷挤压波 ——
        hullWaveTimer += Time.deltaTime;
        if (hullWaveTimer >= hullWaveInterval)
        {
            hullWaveTimer = 0f;
            EmitHullWave(speedT);
        }

        // —— 第二层：凯尔文 V 形船行波 ——
        kelvinTimer += Time.deltaTime;
        if (kelvinTimer >= kelvinInterval / speedFactor)
        {
            kelvinTimer = 0f;
            EmitKelvinWake(speed, speedT);
        }

        // —— 第三层：船尾湍流 ——
        sternTimer += Time.deltaTime;
        if (sternTimer >= sternInterval / speedFactor)
        {
            sternTimer = 0f;
            EmitSternTurbulence(speedT);
        }

        // —— 第四层：远距离余波 ——
        distantTimer += Time.deltaTime;
        if (distantTimer >= distantInterval / speedFactor)
        {
            distantTimer = 0f;
            EmitDistantRipple(speedT);
        }
    }


    // ==================================================
    //  第一层：船舷挤压波
    //  紧贴船体两侧，船头高船尾低，跟随船体移动
    // ==================================================

    ParticleSystem CreateHullWaveSystem()
    {
        GameObject obj = new GameObject("HullWave_PS");
        obj.transform.position = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = 0.2f;
        main.startLifetime = hullWaveLifetime;
        main.startSpeed = 0f;
        main.maxParticles = hullWaveMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = hullWaveColor;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        // 随时间快速淡出
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(hullWaveColor, 0f),
                new GradientColorKey(hullWaveColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(hullWaveColor.a, 0f),
                new GradientAlphaKey(hullWaveColor.a * 0.5f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = foamMaterial;

        ps.Stop();
        return ps;
    }


    void EmitHullWave(float speedT)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < hullWaveSegments; i++)
            {
                // t: 0=船头, 1=船尾
                float t = (float)i / (hullWaveSegments - 1);

                float z = Mathf.Lerp(bowOffset, sternOffset, t);

                // 向外微张，船头处张角更大
                float outward = hullHalfWidth
                    * (1f + t * 0.15f);

                Vector3 localPos = new Vector3(
                    side * outward,
                    0f,
                    z
                );

                Vector3 worldPos =
                    transform.TransformPoint(localPos);
                worldPos.y = waterLevel + 0.03f;

                // 船头大、船尾小
                float size = Mathf.Lerp(
                    hullWaveBowSize,
                    hullWaveSternSize,
                    t
                ) * (0.4f + speedT * 0.6f);

                // 向外溅出速度
                Vector3 outwardDir =
                    transform.right * side;
                Vector3 velocity =
                    outwardDir * hullWaveOutwardSpeed
                    + Vector3.up * 0.2f * (1f - t);

                var ep = new ParticleSystem.EmitParams();
                ep.position = worldPos;
                ep.startSize = size;
                ep.velocity = velocity;
                ep.startColor = hullWaveColor;

                hullWavePS.Emit(ep, 1);
            }
        }
    }


    // ==================================================
    //  第二层：凯尔文 V 形船行波
    //  固定 V 角，弧形细涟漪，无白沫，振幅随距离衰减
    // ==================================================

    ParticleSystem CreateKelvinSystem()
    {
        GameObject obj = new GameObject("KelvinWake_PS");
        obj.transform.position = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = 1f;
        main.startLifetime = kelvinLifetime;
        main.startSpeed = 0f;
        main.maxParticles = kelvinMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = kelvinColor;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        // 随时间放大：模拟涟漪扩散
        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.05f);
        sizeCurve.AddKey(0.15f, 0.2f);
        sizeCurve.AddKey(0.5f, 0.6f);
        sizeCurve.AddKey(1f, 1f);
        sizeOverLife.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 淡入淡出：先显现后消散
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(kelvinColor, 0f),
                new GradientColorKey(kelvinColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(kelvinColor.a, 0.15f),
                new GradientAlphaKey(kelvinColor.a * 0.7f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode =
            ParticleSystemRenderMode.HorizontalBillboard;
        renderer.material = ringMaterial;

        ps.Stop();
        return ps;
    }


    void EmitKelvinWake(float speed, float speedT)
    {
        // 从船头位置发射环形涟漪
        Vector3 bowPos = transform.TransformPoint(
            new Vector3(0f, 0f, bowOffset)
        );
        bowPos.y = waterLevel + 0.02f;

        // 涟漪最大半径 = 船速 × tan(半角) × 寿命
        // 保证 V 角固定不随船速变化
        float tanAngle =
            Mathf.Tan(kelvinHalfAngle * Mathf.Deg2Rad);
        float maxRadius = speed * tanAngle * kelvinLifetime;

        // 基础大小不小于最小值
        float startSize = Mathf.Max(
            maxRadius,
            kelvinBaseSize
        );

        var ep = new ParticleSystem.EmitParams();
        ep.position = bowPos;
        ep.startSize = startSize;
        ep.startColor = new Color(
            kelvinColor.r,
            kelvinColor.g,
            kelvinColor.b,
            kelvinColor.a * (0.5f + speedT * 0.5f)
        );

        kelvinPS.Emit(ep, 1);
    }


    // ==================================================
    //  第三层：船尾湍流
    //  大面积混乱泡沫，留在原地慢慢消散
    // ==================================================

    ParticleSystem CreateSternSystem()
    {
        GameObject obj = new GameObject("SternTurbulence_PS");
        obj.transform.position = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = sternParticleSize;
        main.startLifetime = sternLifetime;
        main.startSpeed = 0f;
        main.maxParticles = sternMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = sternFoamColor;
        main.gravityModifier = 0.3f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        // 随时间淡出
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(sternFoamColor, 0f),
                new GradientColorKey(sternFoamColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(sternFoamColor.a, 0f),
                new GradientAlphaKey(sternFoamColor.a * 0.6f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = foamMaterial;

        ps.Stop();
        return ps;
    }


    void EmitSternTurbulence(float speedT)
    {
        // 在船尾后方随机位置发射多个粒子
        int count = Mathf.RoundToInt(2 + speedT * 4);

        for (int i = 0; i < count; i++)
        {
            Vector3 localPos = new Vector3(
                Random.Range(-sternSpread, sternSpread),
                0f,
                sternOffset - Random.Range(0f, sternSpread)
            );

            Vector3 worldPos = transform.TransformPoint(localPos);
            worldPos.y = waterLevel + 0.04f;

            // 随机方向速度，模拟混乱翻滚
            Vector3 velocity = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(0.2f, 0.8f),
                Random.Range(-1f, 1f)
            ) * sternRandomSpeed * (0.5f + speedT * 0.5f);

            float size = sternParticleSize
                * Random.Range(0.5f, 1.5f)
                * (0.6f + speedT * 0.4f);

            var ep = new ParticleSystem.EmitParams();
            ep.position = worldPos;
            ep.startSize = size;
            ep.velocity = velocity;
            ep.startColor = sternFoamColor;

            sternPS.Emit(ep, 1);
        }
    }


    // ==================================================
    //  第四层：远距离余波
    //  极低振幅，仅光影晃动，缓慢衰减
    // ==================================================

    ParticleSystem CreateDistantSystem()
    {
        GameObject obj = new GameObject("DistantRipple_PS");
        obj.transform.position = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = 1f;
        main.startLifetime = distantLifetime;
        main.startSpeed = 0f;
        main.maxParticles = distantMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = distantColor;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        // 缓慢扩散
        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.05f);
        sizeCurve.AddKey(0.3f, 0.2f);
        sizeCurve.AddKey(1f, 1f);
        sizeOverLife.size =
            new ParticleSystem.MinMaxCurve(distantMaxSize, sizeCurve);

        // 极缓慢淡出
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(distantColor, 0f),
                new GradientColorKey(distantColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(distantColor.a, 0.2f),
                new GradientAlphaKey(distantColor.a * 0.5f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode =
            ParticleSystemRenderMode.HorizontalBillboard;
        renderer.material = ringMaterial;

        ps.Stop();
        return ps;
    }


    void EmitDistantRipple(float speedT)
    {
        // 在船尾后方较远处发射
        Vector3 localPos = new Vector3(
            Random.Range(-hullHalfWidth * 2f, hullHalfWidth * 2f),
            0f,
            sternOffset - Random.Range(0.5f, 2f)
        );

        Vector3 worldPos = transform.TransformPoint(localPos);
        worldPos.y = waterLevel + 0.01f;

        var ep = new ParticleSystem.EmitParams();
        ep.position = worldPos;
        ep.startSize = distantMaxSize;
        ep.startColor = distantColor;

        distantPS.Emit(ep, 1);
    }


    // ==================================================
    //  纹理生成
    // ==================================================

    /// <summary>
    /// 柔和圆形泡沫纹理，用于船舷浪和船尾湍流。
    /// </summary>
    Material CreateFoamMaterial()
    {
        int size = 64;
        Texture2D tex = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        float center = size / 2f;
        float radius = size * 0.42f;

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(center, center)
                );

                float alpha = Mathf.Clamp01(1f - dist / radius);
                alpha = alpha * alpha;

                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;
        return mat;
    }


    /// <summary>
    /// 多层高斯环形纹理，用于凯尔文波纹和远距离余波。
    /// </summary>
    Material CreateRingMaterial()
    {
        int size = 256;
        Texture2D tex = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        float center = size / 2f;

        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(center, center)
                );

                float normDist = dist / center;

                float alpha = 0f;

                // 主波环
                alpha += GaussianRing(normDist, 0.45f, 0.05f, 1f);
                // 内层次波环
                alpha += GaussianRing(normDist, 0.28f, 0.035f, 0.4f);
                // 外层扩散环
                alpha += GaussianRing(normDist, 0.72f, 0.07f, 0.25f);

                alpha = Mathf.Clamp01(alpha);

                pixels[y * size + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;
        return mat;
    }


    /// <summary>
    /// 高斯环形波：比硬边渐变更柔和自然。
    /// </summary>
    float GaussianRing(
        float dist,
        float ringPos,
        float width,
        float amplitude)
    {
        float diff = dist - ringPos;
        return amplitude
            * Mathf.Exp(-(diff * diff) / (2f * width * width));
    }
}
