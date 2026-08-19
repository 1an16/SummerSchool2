using System.Collections.Generic;
using UnityEngine;

public class BoatRippleEffect : MonoBehaviour
{
    [Header("水面设置")]
    [Tooltip("水面高度（世界坐标 Y），应与 BuoyancyObject 的 waterLevel 一致。")]
    public float waterLevel = 0f;

    [Tooltip("船头局部 Z 偏移（前进方向 +Z）。")]
    public float bowOffset = 0.5f;

    [Tooltip("船尾局部 Z 偏移。")]
    public float sternOffset = -0.5f;

    [Tooltip("船体半宽。")]
    public float hullHalfWidth = 0.4f;

    [Tooltip("触发效果的最小速度。")]
    public float minSpeed = 0.3f;

    [Tooltip("效果强度参考速度。")]
    public float refSpeed = 3f;


    [Header("尾迹 Trail")]
    [Tooltip("尾迹颜色。")]
    public Color trailColor = new Color(1f, 1f, 1f, 0.6f);

    [Tooltip("尾迹初始宽度。")]
    public float trailStartWidth = 0.3f;

    [Tooltip("尾迹末端宽度。")]
    public float trailEndWidth = 0.05f;

    [Tooltip("尾迹持续时间（秒）。")]
    public float trailTime = 4f;

    [Tooltip("尾迹纹理平铺次数。")]
    public float trailTextureTiling = 3f;


    [Header("扩散涟漪")]
    [Tooltip("涟漪颜色。")]
    public Color rippleColor = new Color(1f, 1f, 1f, 0.5f);

    [Tooltip("涟漪最大数量。")]
    public int rippleMaxParticles = 120;

    [Tooltip("涟漪初始大小。")]
    public float rippleStartSize = 0.5f;

    [Tooltip("涟漪最大扩散大小。")]
    public float rippleMaxSize = 6f;

    [Tooltip("涟漪寿命（秒）。")]
    public float rippleLifetime = 2.5f;

    [Tooltip("涟漪发射基础间隔（秒），随速度缩短。")]
    public float rippleInterval = 0.15f;


    [Header("船头浪花")]
    [Tooltip("浪花颜色。")]
    public Color bowFoamColor = new Color(1f, 1f, 1f, 0.8f);

    [Tooltip("浪花最大数量。")]
    public int bowMaxParticles = 60;

    [Tooltip("浪花粒子大小。")]
    public float bowParticleSize = 0.05f;

    [Tooltip("浪花初始速度。")]
    public float bowSpeed = 2f;

    [Tooltip("浪花寿命（秒）。")]
    public float bowLifetime = 0.5f;


    private Rigidbody rb;
    private float rippleTimer;

    private TrailRenderer leftTrail;
    private TrailRenderer rightTrail;

    private ParticleSystem ripplePS;
    private ParticleSystem bowPS;

    private Material ringMaterial;
    private Material foamMaterial;
    private Material trailMaterial;


    void Start()
    {
        rb = GetComponent<Rigidbody>();

        ringMaterial = CreateRingMaterial();
        foamMaterial = CreateFoamMaterial();
        trailMaterial = CreateTrailMaterial();

        leftTrail = CreateTrail("Trail_L", -hullHalfWidth);
        rightTrail = CreateTrail("Trail_R", hullHalfWidth);

        ripplePS = CreateRippleSystem();
        bowPS = CreateBowFoam();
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
        bool moving = speed >= minSpeed;
        float speedT = Mathf.Clamp01(speed / refSpeed);

        // —— 尾迹 Trail ——
        UpdateTrails(moving, speedT);

        // —— 扩散涟漪 ——
        if (moving)
        {
            rippleTimer += Time.deltaTime;
            float interval =
                rippleInterval / Mathf.Clamp(speed, 0.5f, 5f);

            if (rippleTimer >= interval)
            {
                rippleTimer = 0f;
                EmitRipple(speedT);
            }
        }

        // —— 船头浪花 ——
        if (moving)
        {
            EmitBowFoam(horizontalVel, speedT);
        }
    }


    // ==================================================
    //  尾迹 Trail
    // ==================================================

    TrailRenderer CreateTrail(string name, float sideOffset)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform);

        // 放在船尾、水面高度
        obj.transform.localPosition = new Vector3(
            sideOffset,
            waterLevel - transform.position.y + 0.02f,
            sternOffset
        );

        TrailRenderer tr = obj.AddComponent<TrailRenderer>();

        tr.time = trailTime;
        tr.startWidth = trailStartWidth;
        tr.endWidth = trailEndWidth;
        tr.startColor = trailColor;
        tr.endColor = new Color(
            trailColor.r,
            trailColor.g,
            trailColor.b,
            0f
        );

        tr.minVertexDistance = 0.1f;
        tr.textureMode = LineTextureMode.Tile;
        tr.alignment = LineAlignment.TransformZ;
        tr.numCapVertices = 4;

        tr.material = trailMaterial;
        tr.generateLightingData = false;

        // 随速度动态调整宽度的初始值
        tr.emitting = false;

        return tr;
    }


    void UpdateTrails(bool moving, float speedT)
    {
        // 移动时开启 Trail，宽度随速度变化
        leftTrail.emitting = moving;
        rightTrail.emitting = moving;

        float width = trailStartWidth * (0.4f + speedT * 0.6f);
        leftTrail.startWidth = width;
        rightTrail.startWidth = width;
    }


    // ==================================================
    //  扩散涟漪
    // ==================================================

    ParticleSystem CreateRippleSystem()
    {
        GameObject obj = new GameObject("Ripples");
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = 1f;
        main.startLifetime = rippleLifetime;
        main.startSpeed = 0f;
        main.maxParticles = rippleMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.01f;

        // 随时间扩散
        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.08f);
        sizeCurve.AddKey(0.25f, 0.3f);
        sizeCurve.AddKey(1f, 1f);
        sizeOverLife.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 先显现再淡出
        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(rippleColor, 0f),
                new GradientColorKey(rippleColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(rippleColor.a, 0.15f),
                new GradientAlphaKey(rippleColor.a, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color =
            new ParticleSystem.MinMaxGradient(gradient);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode =
            ParticleSystemRenderMode.HorizontalBillboard;
        renderer.material = ringMaterial;

        ps.Stop();
        return ps;
    }


    void EmitRipple(float speedT)
    {
        // 船体中心位置、水面高度
        Vector3 pos = new Vector3(
            transform.position.x,
            waterLevel + 0.02f,
            transform.position.z
        );

        ripplePS.transform.position = pos;

        var main = ripplePS.main;
        main.startSize =
            rippleStartSize * (0.6f + speedT * 0.4f);

        ripplePS.Emit(1);
    }


    // ==================================================
    //  船头浪花
    // ==================================================

    ParticleSystem CreateBowFoam()
    {
        GameObject obj = new GameObject("BowFoam");
        obj.transform.SetParent(transform);
        obj.transform.localPosition =
            new Vector3(0f, 0f, bowOffset);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = bowParticleSize;
        main.startLifetime = bowLifetime;
        main.startSpeed = bowSpeed;
        main.maxParticles = bowMaxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = bowFoamColor;
        main.gravityModifier = 1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.05f;

        // 随时间缩小并淡出
        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0.3f);
        sizeOverLife.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(bowFoamColor, 0f),
                new GradientColorKey(bowFoamColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(bowFoamColor.a, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLife.color =
            new ParticleSystem.MinMaxGradient(gradient);

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = foamMaterial;

        ps.Stop();
        return ps;
    }


    void EmitBowFoam(Vector3 velocity, float speedT)
    {
        Vector3 pos = transform.TransformPoint(
            new Vector3(0f, 0f, bowOffset)
        );
        pos.y = waterLevel + 0.05f;

        bowPS.transform.position = pos;
        bowPS.transform.rotation =
            Quaternion.LookRotation(velocity);

        var main = bowPS.main;
        main.startSize = bowParticleSize * (0.5f + speedT);
        main.startSpeed = bowSpeed * (0.5f + speedT);

        int count = Mathf.RoundToInt(speedT * 3f) + 1;
        bowPS.Emit(count);
    }


    // ==================================================
    //  纹理生成
    // ==================================================

    /// <summary>
    /// 多层高斯环形纹理，模拟真实水波涟漪。
    /// </summary>
    Material CreateRingMaterial()
    {
        int size = 256;
        Texture2D tex = new Texture2D(
            size, size, TextureFormat.RGBA32, false);

        float center = size / 2f;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(center, center)
                ) / center;

                float alpha = 0f;
                alpha += GaussianRing(dist, 0.45f, 0.06f, 1f);
                alpha += GaussianRing(dist, 0.28f, 0.04f, 0.5f);
                alpha += GaussianRing(dist, 0.72f, 0.08f, 0.3f);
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
    /// 柔和圆形泡沫纹理，用于浪花粒子。
    /// </summary>
    Material CreateFoamMaterial()
    {
        int size = 64;
        Texture2D tex = new Texture2D(
            size, size, TextureFormat.RGBA32, false);

        float center = size / 2f;
        float radius = size * 0.4f;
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
    /// 尾迹纹理：横向拉伸的泡沫条纹。
    /// </summary>
    Material CreateTrailMaterial()
    {
        int w = 64;
        int h = 16;
        Texture2D tex = new Texture2D(
            w, h, TextureFormat.RGBA32, false);

        Color[] pixels = new Color[w * h];

        for (int x = 0; x < w; x++)
        {
            // 沿长度方向有泡沫疏密变化
            float xFade = Mathf.Sin(x / (float)w * Mathf.PI * 2f);
            xFade = Mathf.Clamp01(xFade * 0.5f + 0.5f);

            for (int y = 0; y < h; y++)
            {
                // 边缘渐变
                float yFade = 1f - Mathf.Abs(
                    (y - h * 0.5f) / (h * 0.5f)
                );
                yFade = yFade * yFade;

                float alpha = xFade * yFade * 0.7f;
                pixels[y * w + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Repeat;

        Material mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = tex;
        mat.mainTextureScale =
            new Vector2(trailTextureTiling, 1f);
        return mat;
    }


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
