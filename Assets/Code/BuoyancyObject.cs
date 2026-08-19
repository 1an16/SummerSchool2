using System.Collections.Generic;
using UnityEngine;

public class BuoyancyObject : MonoBehaviour
{
    [Header("水设置")]
    [Tooltip("水面高度（世界坐标 Y）。")]
    public float waterLevel = 0f;

    [Tooltip("水的密度 kg/m³，淡水约1000，海水约1025。")]
    public float waterDensity = 1000f;

    [Tooltip("重力加速度 m/s²。")]
    public float gravity = 9.81f;

    [Header("体素化")]
    [Tooltip("每轴细分数，值越大越精确但越耗性能。")]
    public int voxelResolution = 4;

    [Header("浮力限制")]
    [Tooltip("最大浮力倍数（相对重力），防止完全浸没时弹飞。1=恰好抵消重力，2=两倍向上力。")]
    public float maxBuoyancyMultiplier = 1.2f;

    [Header("水阻力")]
    [Tooltip("浸没时的线性阻力系数。")]
    public float waterLinearDrag = 4f;

    [Tooltip("浸没时的角阻力系数。")]
    public float waterAngularDrag = 4f;

    [Tooltip("额外的垂直速度阻尼，专治上下弹跳。")]
    public float verticalDamping = 3f;

    [Header("调试")]
    public bool showGizmos = true;


    private Rigidbody rb;
    private Mesh mesh;
    private Vector3[] localVoxels;
    private float volumePerVoxel;
    private float voxelHeight;


    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        MeshFilter meshFilter = GetComponent<MeshFilter>();

        if (rb == null || meshFilter == null)
        {
            Debug.LogError(
                "BuoyancyObject 需要 Rigidbody 和 MeshFilter",
                this
            );

            enabled = false;
            return;
        }

        mesh = meshFilter.sharedMesh;

        // 开启重力，让浮力有东西可以对抗
        rb.useGravity = true;

        // —— 算出不规则物体体积 ——
        // 有符号四面体法：对每个三角面与原点构成四面体，
        // 求有符号体积之和，取绝对值即为网格体积。
        float localVolume = CalculateMeshVolume(mesh);

        // 局部体积 → 世界体积（考虑缩放）
        Vector3 scale = transform.lossyScale;
        float worldVolume =
            localVolume *
            Mathf.Abs(scale.x * scale.y * scale.z);

        // —— 体素化 ——
        // 在网格包围盒内生成均匀采样点，仅保留位于网格内部的点。
        GenerateVoxels();

        if (localVoxels == null || localVoxels.Length == 0)
        {
            Debug.LogError("体素化失败：没有生成任何体素", this);
            enabled = false;
            return;
        }

        // 每个体素代表的体积
        volumePerVoxel = worldVolume / localVoxels.Length;

        // 估算体素高度，用于深度渐变计算
        Bounds bounds = mesh.bounds;
        voxelHeight = bounds.size.y / voxelResolution * transform.lossyScale.y;

        Debug.Log(
            $"[BuoyancyObject] 世界体积={worldVolume:F4}  " +
            $"体素数={localVoxels.Length}  " +
            $"每体素体积={volumePerVoxel:F6}",
            this
        );
    }


    void FixedUpdate()
    {
        if (localVoxels == null)
        {
            return;
        }

        // —— 深度渐变浮力 ——
        // 体素浸没越深力越大，接近水面时力平滑过渡，
        // 消除二元跳变导致的振荡弹跳。
        float totalBuoyancyForce = 0f;
        int submergedCount = 0;

        foreach (Vector3 lv in localVoxels)
        {
            Vector3 worldPos = transform.TransformPoint(lv);
            float depth = waterLevel - worldPos.y;

            if (depth <= 0f)
            {
                continue;
            }

            submergedCount++;

            // 深度因子：体素完全在水面下 → 1，刚好在水面 → 0
            float depthFactor = Mathf.Clamp01(depth / voxelHeight);

            float force =
                waterDensity * gravity * volumePerVoxel * depthFactor;

            totalBuoyancyForce += force;

            rb.AddForceAtPosition(
                Vector3.up * force,
                worldPos,
                ForceMode.Force
            );
        }

        if (submergedCount == 0)
        {
            return;
        }

        // —— 限制总浮力，防止完全浸没时弹飞 ——
        // 如果总浮力超过上限，本帧追加一个反向修正力
        float weight = rb.mass * gravity;
        float maxForce = weight * maxBuoyancyMultiplier;

        if (totalBuoyancyForce > maxForce)
        {
            float excess = totalBuoyancyForce - maxForce;
            rb.AddForce(
                Vector3.down * excess,
                ForceMode.Force
            );
        }

        // —— 水阻力（与浸没比例成正比） ——
        float ratio =
            (float)submergedCount / localVoxels.Length;

        rb.AddForce(
            -rb.velocity * waterLinearDrag * ratio,
            ForceMode.Force
        );

        rb.AddTorque(
            -rb.angularVelocity * waterAngularDrag * ratio,
            ForceMode.Force
        );

        // —— 垂直速度阻尼 ——
        // 专治水面上下弹跳，浸没越深阻尼越大
        if (rb.velocity.y > 0f)
        {
            rb.AddForce(
                Vector3.down * rb.velocity.y *
                verticalDamping * ratio,
                ForceMode.Force
            );
        }
    }


    /// <summary>
    /// 有符号四面体法计算网格体积。
    /// </summary>
    float CalculateMeshVolume(Mesh m)
    {
        Vector3[] vertices = m.vertices;
        int[] triangles = m.triangles;
        float volume = 0f;

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 v0 = vertices[triangles[i]];
            Vector3 v1 = vertices[triangles[i + 1]];
            Vector3 v2 = vertices[triangles[i + 2]];

            volume +=
                Vector3.Dot(
                    Vector3.Cross(v0, v1),
                    v2
                ) / 6f;
        }

        return Mathf.Abs(volume);
    }


    /// <summary>
    /// 在网格包围盒内均匀生成体素采样点，
    /// 仅保留位于网格内部的点。
    /// </summary>
    void GenerateVoxels()
    {
        List<Vector3> voxels = new List<Vector3>();

        Bounds bounds = mesh.bounds;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3 step = (max - min) / voxelResolution;

        for (int x = 0; x < voxelResolution; x++)
        {
            for (int y = 0; y < voxelResolution; y++)
            {
                for (int z = 0; z < voxelResolution; z++)
                {
                    // 取体素格中心，避免落在边界上
                    Vector3 point = min + new Vector3(
                        step.x * (x + 0.5f),
                        step.y * (y + 0.5f),
                        step.z * (z + 0.5f)
                    );

                    if (IsPointInsideMesh(point))
                    {
                        voxels.Add(point);
                    }
                }
            }
        }

        localVoxels = voxels.ToArray();
    }


    /// <summary>
    /// 射线法判断点是否在网格内部：
    /// 从该点向 +Y 方向射出射线，
    /// 与三角面相交次数为奇数则在内。
    /// </summary>
    bool IsPointInsideMesh(Vector3 point)
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        int count = 0;
        Vector3 rayDir = Vector3.up;

        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = vertices[triangles[i]];
            Vector3 b = vertices[triangles[i + 1]];
            Vector3 c = vertices[triangles[i + 2]];

            if (RayTriangleIntersect(point, rayDir, a, b, c))
            {
                count++;
            }
        }

        return count % 2 == 1;
    }


    /// <summary>
    /// Möller–Trumbore 射线-三角形相交检测。
    /// </summary>
    bool RayTriangleIntersect(
        Vector3 rayOrigin,
        Vector3 rayDir,
        Vector3 a,
        Vector3 b,
        Vector3 c)
    {
        Vector3 edge1 = b - a;
        Vector3 edge2 = c - a;
        Vector3 h = Vector3.Cross(rayDir, edge2);
        float det = Vector3.Dot(edge1, h);

        if (Mathf.Abs(det) < 1e-6f)
        {
            return false;
        }

        float invDet = 1f / det;
        Vector3 s = rayOrigin - a;
        float u = Vector3.Dot(s, h) * invDet;

        if (u < 0f || u > 1f)
        {
            return false;
        }

        Vector3 q = Vector3.Cross(s, edge1);
        float v = Vector3.Dot(rayDir, q) * invDet;

        if (v < 0f || u + v > 1f)
        {
            return false;
        }

        float t = Vector3.Dot(edge2, q) * invDet;
        return t > 0f;
    }


    void OnDrawGizmos()
    {
        if (!showGizmos || localVoxels == null)
        {
            return;
        }

        foreach (Vector3 lv in localVoxels)
        {
            Vector3 worldPos = transform.TransformPoint(lv);
            bool submerged = worldPos.y < waterLevel;

            Gizmos.color = submerged ? Color.cyan : Color.red;
            Gizmos.DrawWireCube(worldPos, Vector3.one * 0.05f);
        }
    }
}
