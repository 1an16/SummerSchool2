using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;   // 要跟随的物体
    public Vector3 offset;     // 摄像机和物体的距离
    public float smoothSpeed = 5f;

    void Start()
    {
        // 如果没有手动设置距离，自动计算
        if (offset == Vector3.zero && target != null)
        {
            offset = transform.position - target.position;
        }
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        // 目标位置
        Vector3 desiredPosition = target.position + offset;

        // 平滑移动
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );

        // 镜头始终看向物体
        transform.LookAt(target);
    }
}