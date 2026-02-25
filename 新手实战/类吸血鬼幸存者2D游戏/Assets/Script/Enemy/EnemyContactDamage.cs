using UnityEngine;

/// <summary>
/// 用途：敌人接触玩家时造成伤害（碰撞伤害）
/// 为什么要单独写一个脚本：
/// - 追踪移动是 EnemyChase 的职责
/// - 造成伤害是另外一个职责（分开更清晰，也方便以后做不同敌人伤害）
/// </summary>
public class EnemyContactDamage : MonoBehaviour
{
    [Header("每次接触造成的伤害")]
    [SerializeField] private int damage = 1;

    /// <summary>
    /// OnCollisionStay2D：当两个 Collider2D 持续接触时，会每个物理帧触发
    /// 但玩家侧有 invincibleDuration（无敌时间），所以不会每帧都扣血
    /// </summary>
    private void OnCollisionStay2D(Collision2D collision)
    {
        // 尝试在“碰到的物体”上找到 PlayerHealth 组件
        PlayerHealth player = collision.collider.GetComponent<PlayerHealth>();

        // 找到了说明碰到的是玩家，就扣血
        if (player != null)
        {
            player.TakeDamage(damage);
        }
    }
}
