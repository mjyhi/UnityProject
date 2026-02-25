using UnityEngine;

/// <summary>
/// 用途：管理敌人血量（HP）与死亡逻辑
/// 你会用到它做什么：
/// - 子弹命中敌人时：调用 TakeDamage(1)
/// - 以后做暴击/升级：修改伤害数值即可
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Header("最大血量")]
    [SerializeField] private int maxHP = 3;

    [Header("死亡掉落的经验球预制体（拖 XPOrb.prefab 进来）")]
    [SerializeField] private GameObject xpOrbPrefab;

    private int currentHP;

    private void Awake()
    {
        // 敌人生成时满血
        currentHP = maxHP;
    }

    private void OnEnable()
    {
        // 用途：对象池复用时，敌人再次出现必须是满血
        currentHP = maxHP;
    }


    /// <summary>
    /// 用途：敌人受到伤害
    /// amount：扣多少血
    /// </summary>
    public void TakeDamage(int amount)
    {
        int dmg = Mathf.Max(1, amount);
        currentHP -= dmg;

        // 可用于调试：确认确实扣血了
        // Debug.Log($"Enemy hit! HP: {currentHP}/{maxHP}");

        if (currentHP <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// 用途：敌人死亡
    /// 目前先做最简单：直接销毁
    /// 后面可以加掉落经验、死亡特效、音效等
    /// </summary>
    private void Die()
    {
        if (xpOrbPrefab != null)
        {
            Instantiate(xpOrbPrefab, transform.position, Quaternion.identity);
        }

        EnemyPool pool = FindObjectOfType<EnemyPool>();
        if (pool != null) pool.Despawn(gameObject);
        else Destroy(gameObject);

    }
}
