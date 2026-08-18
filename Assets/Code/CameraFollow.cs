using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Follow Target")]
    [Tooltip("拖入 Boat 下作为相机锚点的空物体。")]
    public Transform target;

    [Tooltip("相对于 Target 本地坐标的额外位置偏移。")]
    public Vector3 offset;

    [Tooltip("相对于 Target 本地旋转的额外欧拉角偏移。")]
    public Vector3 rotationOffset;

    [Header("Smoothing")]
    [Min(0f)]
    public float smoothSpeed = 5f;

    [Min(0f)]
    public float rotationSmoothSpeed = 8f;


    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        // offset 使用 Target 的本地坐标，因此 Target 旋转时相机位置也会绕船旋转。
        Vector3 desiredPosition = target.TransformPoint(offset);
        Quaternion desiredRotation =
            target.rotation * Quaternion.Euler(rotationOffset);

        float positionBlend = GetBlendFactor(smoothSpeed);
        float rotationBlend = GetBlendFactor(rotationSmoothSpeed);

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            positionBlend
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            rotationBlend
        );
    }


    float GetBlendFactor(float speed)
    {
        if (speed <= 0f)
        {
            return 1f;
        }

        // 指数平滑不受帧率影响；数值越大，跟随越紧。
        return 1f - Mathf.Exp(-speed * Time.deltaTime);
    }
}
