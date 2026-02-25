using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 用途：维护“当前场上存活的敌人列表”，供玩家自动瞄准/找最近敌人使用。
/// 为什么要做：避免 PlayerAutoShooter 每次开火都 FindObjectsOfType 全场扫描（敌人多会卡）。
///
/// 使用方式：
/// 1) 场景里放一个空物体 EnemyRegistry，并挂这个脚本
/// 2) 敌人Prefab上挂 EnemyRegister（见下一个脚本），敌人启用/禁用会自动注册/注销
/// 3) PlayerAutoShooter 调 EnemyRegistry.Instance.FindNearestEnemy(...)
/// </summary>
public class EnemyRegistry : MonoBehaviour
{
    public static EnemyRegistry Instance { get; private set; }

    // 存 EnemyChase（你现有的敌人追踪脚本），方便直接拿到 transform.position
    private readonly List<EnemyChase> enemies = new List<EnemyChase>(128);

    private void Awake()
    {
        // 简单单例：场景里只放一个 EnemyRegistry 就行
        Instance = this;
    }

    /// <summary>
    /// 用途：敌人启用时注册
    /// </summary>
    public void Register(EnemyChase enemy)
    {
        if (enemy == null) return;
        if (!enemies.Contains(enemy)) enemies.Add(enemy);
    }

    /// <summary>
    /// 用途：敌人回收/禁用时注销
    /// </summary>
    public void Unregister(EnemyChase enemy)
    {
        if (enemy == null) return;
        enemies.Remove(enemy);
    }

    /// <summary>
    /// 用途：找到离 fromPos 最近的敌人
    /// 返回：最近的 EnemyChase；如果当前没敌人则返回 null
    /// 说明：这里顺便清理已被销毁/失活的引用（防御性处理）
    /// </summary>
    public EnemyChase FindNearestEnemy(Vector3 fromPos)
    {
        EnemyChase nearest = null;
        float bestSqr = float.MaxValue;

        // 从后往前遍历，方便 RemoveAt
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyChase e = enemies[i];

            // 如果对象被销毁或已失活，清理掉
            if (e == null || !e.gameObject.activeInHierarchy)
            {
                enemies.RemoveAt(i);
                continue;
            }

            float sqr = (e.transform.position - fromPos).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = e;
            }
        }

        return nearest;
    }
}
