using UnityEngine;

/// <summary>
/// 用途：让摄像机在 2D 俯视角游戏中平滑跟随玩家。
/// 关键点：
/// 1) 只跟随玩家的 X/Y，不改变摄像机的 Z（2D 默认 Z 通常是 -10）
/// 2) 使用 Lerp 做平滑过渡，避免镜头“瞬移”造成晃动
/// 3) 使用 LateUpdate：等玩家先移动完，再移动摄像机，画面更稳定
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    [Header("跟随目标：把 Player 拖到这里")]
    [SerializeField] private Transform target;

    [Header("平滑速度：越大越紧跟，越小越有“拖尾感”")]
    [SerializeField] private float smoothSpeed = 10f;

    // 摄像机的 Z 一般固定（例如 -10），我们记录下来，防止跟随时被改动
    private float fixedZ;

    private void Awake()
    {
        // 记录当前摄像机的 Z
        fixedZ = transform.position.z;
    }

    private void LateUpdate()
    {
        // 如果你还没绑定 Player，这里直接返回，避免报空引用
        if (target == null) return;

        // 期望位置：玩家的 x/y + 摄像机固定的 z
        Vector3 desiredPos = new Vector3(target.position.x, target.position.y, fixedZ);

        // Lerp：从当前位置平滑移动到期望位置
        // smoothSpeed * Time.deltaTime 控制“每一帧移动的比例”，保证不同帧率手感一致
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPos,
            smoothSpeed * Time.deltaTime
        );
    }
}
