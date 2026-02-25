using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 用途：敌人对象池（复用敌人，减少 Instantiate/Destroy 卡顿）
/// 你会用它做什么：
/// - EnemySpawner 刷怪时：从池里 Spawn
/// - EnemyHealth 死亡时：回收到池里 Despawn
///
/// 额外机制：
/// - maxAlive：限制“场上最多同时存在多少敌人”（防止数量失控）
/// </summary>
public class EnemyPool : MonoBehaviour
{
    [Header("敌人预制体（Enemy.prefab）")]
    [SerializeField] private GameObject enemyPrefab;

    [Header("开局预创建数量（预热）")]
    [SerializeField] private int prewarmCount = 20;

    [Header("池子最多总容量（避免无限增长）")]
    [SerializeField] private int maxTotal = 200;

    [Header("场上最多同时存在多少敌人（核心限制）")]
    [SerializeField] private int maxAlive = 40;

    // 空闲队列：存放未使用的敌人
    private readonly Queue<GameObject> pool = new Queue<GameObject>();

    // 当前“正在场上”的敌人数量
    public int AliveCount { get; private set; } = 0;

    private void Awake()
    {
        // 预热：提前创建一批敌人并回收，减少运行时抖动
        for (int i = 0; i < prewarmCount; i++)
        {
            GameObject obj = CreateNew();
            Despawn(obj);
        }
    }

    /// <summary>
    /// 用途：生成/取出一个敌人
    /// position：生成位置
    /// rotation：旋转（2D 一般用 identity）
    /// 返回：敌人 GameObject（如果达到 maxAlive 或资源不足会返回 null）
    /// </summary>
    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        // 核心限制：场上敌人达到上限，就不再刷
        if (AliveCount >= maxAlive) return null;

        GameObject obj = null;

        if (pool.Count > 0)
        {
            obj = pool.Dequeue();
        }
        else
        {
            // 池内没货了，且总量没超上限 -> 新建
            if (transform.childCount < maxTotal)
                obj = CreateNew();
            else
                return null; // 超过 maxTotal 也不再创建，保护性能
        }

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);

        AliveCount++;
        return obj;
    }

    /// <summary>
    /// 用途：回收一个敌人（死亡/离场时调用）
    /// </summary>
    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        obj.SetActive(false);
        obj.transform.SetParent(transform);

        // 注意：AliveCount 只在“确实曾经被 Spawn 出去”时才应该 -1
        // 简化处理：只要回收就 -1，避免漏记（正常逻辑下不会重复回收同一个活物体）
        if (AliveCount > 0) AliveCount--;

        // 池子太大就销毁（可选保护）
        if (pool.Count >= maxTotal)
        {
            Destroy(obj);
            return;
        }

        pool.Enqueue(obj);
    }

    private GameObject CreateNew()
    {
        return Instantiate(enemyPrefab, transform);
    }
}
