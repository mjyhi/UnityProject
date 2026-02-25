using UnityEngine;

/// <summary>
/// 用途：经验球的拾取逻辑
/// - 玩家进入触发器时：给玩家加经验并销毁自己
/// </summary>
public class XPOrb : MonoBehaviour
{
    [Header("这颗经验球提供多少经验")]
    [SerializeField] private int xpAmount = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 找玩家身上的 PlayerXP 组件
        PlayerXP playerXP = other.GetComponent<PlayerXP>();
        if (playerXP == null) return;

        // 加经验
        playerXP.AddXP(xpAmount);

        // 吃掉经验球
        Destroy(gameObject);
    }
}
