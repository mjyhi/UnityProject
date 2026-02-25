using UnityEngine;

/// <summary>
/// 用途：让敌人追踪玩家（或任意目标）。
/// 实现方式：
/// 1) 计算从敌人指向目标的方向向量
/// 2) 方向向量归一化（只保留方向）
/// 3) 乘以移动速度，赋值给 Rigidbody2D.velocity
/// 注意：
/// - FixedUpdate 用于物理更新，更稳定
/// - 需要在 Inspector 里把 Player 拖到 Target 槽
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyChase : MonoBehaviour
{
    [Header("追踪目标：把 Player 拖到这里")]
    [SerializeField] private Transform target;

    [Header("移动速度（单位：世界单位/秒）")]
    [SerializeField] private float moveSpeed = 3f;

    // 缓存刚体，避免每帧 GetComponent（性能更好）
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void FixedUpdate()
    {
        // 如果还没绑定目标，就停止移动（避免 NullReference）
        if (target == null)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        // rb.position 是 Vector2（2D 坐标），target.position 是 Vector3
        // 这里把 target.position 强转为 Vector2（自动丢弃 z）
        Vector2 dir = (Vector2)target.position - rb.position;

        // 非常接近目标时停止，避免抖动
        if (dir.sqrMagnitude < 0.0001f)
        {
            rb.velocity = Vector2.zero;
            return;
        }

        // 归一化后乘以速度，得到最终速度向量
        rb.velocity = dir.normalized * moveSpeed;
    }
}
