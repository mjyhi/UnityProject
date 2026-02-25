using UnityEngine;

/// <summary>
/// 用途：管理玩家血量（HP）与受伤逻辑。
/// 你会用到它做什么：
/// - 敌人碰到玩家时：调用 TakeDamage(1)
/// - 子弹/陷阱伤害：调用 TakeDamage(x)
/// - UI 血条显示：读取 CurrentHP / MaxHP
/// 
/// 关键机制：
/// - invincibleDuration：玩家受伤后进入短暂无敌，防止一帧内被连续扣到死
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("最大血量")]
    [SerializeField] private int maxHP = 5;

    [Header("受伤后的无敌时间（秒）")]
    [SerializeField] private float invincibleDuration = 0.5f;

    // 当前血量
    private int currentHP;

    // 无敌计时器：> 0 表示仍处于无敌状态
    private float invincibleTimer = 0f;

    /// <summary>
    /// 对外只读：当前血量
    /// </summary>
    public int CurrentHP => currentHP;

    /// <summary>
    /// 对外只读：最大血量
    /// </summary>
    public int MaxHP => maxHP;

    private void Awake()
    {
        // 游戏开始时，血量充满
        currentHP = maxHP;
    }

    private void Update()
    {
        // 让无敌计时逐渐归零
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
        }

        // 【测试用】按 H 扣 1 点血
        // 目的：先验证血量系统本身是正确的（下一步再接敌人碰撞扣血）
        if (Input.GetKeyDown(KeyCode.H))
        {
            TakeDamage(1);
        }
    }

    /// <summary>
    /// 用途：让玩家受到伤害
    /// amount：扣多少血（例如 1、2、5）
    /// </summary>
    public void TakeDamage(int amount)
    {
        // 如果已经死亡，就不再处理伤害
        if (currentHP <= 0) return;

        // 无敌期间不扣血
        if (invincibleTimer > 0f) return;

        // 扣血（保证至少扣 1 点）
        int dmg = Mathf.Max(1, amount);
        currentHP -= dmg;

        // 进入无敌时间
        invincibleTimer = invincibleDuration;

        UnityEngine.Debug.Log($"Player took {dmg} damage. HP: {currentHP}/{maxHP}");

        // 如果血量归零或更低，触发死亡
        if (currentHP <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 用途：处理玩家死亡
    /// 目前我们先做最简单版：停止移动并打印日志
    /// （后面会替换为 GameOver UI、重开按钮等）
    /// </summary>
    private void Die()
    {
        Debug.Log("Player Dead!");

        // 1) 禁用移动脚本（你已经做对了）
        var movement = GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;

        // 2) 让刚体停止并不再参与物理（关键：防止被怪继续推飞）
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.velocity = Vector2.zero;                 // 立刻停下
            rb.angularVelocity = 0f;                    // 防止旋转
            rb.bodyType = RigidbodyType2D.Static;       // 变成静态：不会再被撞推动
        }

        // 3) 可选：关闭碰撞体（避免怪继续“挤”在你身上）
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
    }

}
