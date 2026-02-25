using System.Collections;
using UnityEngine;

/// <summary>
/// 用途：玩家自动射击（类吸血鬼幸存者核心机制）
/// 核心流程：
/// 1) 协程循环，每隔 fireInterval 秒发射一次
/// 2) 通过 EnemyRegistry 找最近的敌人（避免 FindObjectsOfType 全场扫描）
/// 3) 生成子弹（优先 BulletPool，没有就 Instantiate）
/// 4) 支持升级：
///    - bulletDamage：子弹伤害提升
///    - bulletsPerShot：每次发射子弹数量提升（散射）
/// </summary>
public class PlayerAutoShooter : MonoBehaviour
{
    [Header("子弹预制体（把 Bullet.prefab 拖进来）")]
    [SerializeField] private GameObject bulletPrefab;

    [Header("射击间隔（秒）")]
    [SerializeField] private float fireInterval = 0.5f;

    [Header("子弹生成位置偏移（避免看起来从身体中心冒出来）")]
    [SerializeField] private Vector2 spawnOffset = new Vector2(0.3f, 0f);

    [Header("子弹伤害（升级会提高）")]
    [SerializeField] private int bulletDamage = 1;

    [Header("每次发射子弹数量（升级会提高）")]
    [SerializeField] private int bulletsPerShot = 1;

    [Header("散射角度（度）：子弹越多越分散")]
    [SerializeField] private float spreadAngle = 12f;

    [Header("子弹对象池（拖 BulletPool 进来）")]
    [SerializeField] private BulletPool bulletPool;

    /// <summary>
    /// 用途：给 UI 读取当前射击间隔（秒/发）
    /// </summary>
    public float FireInterval => fireInterval;

    private void Start()
    {
        // 用途：启动自动射击协程
        StartCoroutine(FireLoop());
    }

    /// <summary>
    /// 用途：射击循环（定时发射）
    /// 注意：WaitForSeconds 会受 Time.timeScale 影响
    /// - 当升级面板弹出把 timeScale=0 时，这里会自动暂停，不会继续射击
    /// </summary>
    private IEnumerator FireLoop()
    {
        while (true)
        {
            FireOnce();
            yield return new WaitForSeconds(fireInterval);
        }
    }

    /// <summary>
    /// 用途：发射一次（可能是一颗，也可能是多颗散射），目标为“最近的敌人”。
    /// </summary>
    private void FireOnce()
    {
        // 只有在“既没有池子、也没有预制体”时才返回
        if (bulletPool == null && bulletPrefab == null) return;

        // 1) 找最近敌人（核心优化点：不再 FindObjectsOfType 扫描）
        EnemyChase nearest = FindNearestEnemyFast();
        if (nearest == null) return; // 场上没怪就不射

        // 2) 计算基础方向（指向最近敌人）
        Vector2 baseDir = (nearest.transform.position - transform.position);
        if (baseDir.sqrMagnitude < 0.0001f) return;
        baseDir = baseDir.normalized;

        // 3) 子弹生成位置（固定偏移：简单直观）
        Vector3 spawnPos = transform.position + (Vector3)spawnOffset;

        // 4) 多弹道散射发射
        int count = Mathf.Max(1, bulletsPerShot);

        for (int i = 0; i < count; i++)
        {
            // 计算角度：
            // - 1 发：0°
            // - 3 发：-spreadAngle, 0, +spreadAngle
            float angle = 0f;
            if (count > 1)
            {
                float t = i / (count - 1f); // 0..1
                angle = Mathf.Lerp(-spreadAngle, spreadAngle, t);
            }

            // 将基础方向旋转 angle 度，得到本发子弹方向
            Vector2 shotDir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * (Vector3)baseDir);

            // 生成子弹（优先对象池）
            GameObject bulletObj = bulletPool != null
                ? bulletPool.Spawn(spawnPos, Quaternion.identity)
                : Instantiate(bulletPrefab, spawnPos, Quaternion.identity);

            // 池子满了/返回 null：直接不发射，保护性能
            if (bulletObj == null) return;

            // 把升级后的伤害/方向传给子弹
            Bullet bullet = bulletObj.GetComponent<Bullet>();
            if (bullet != null)
            {
                bullet.SetDamage(bulletDamage);
                bullet.Init(shotDir);
            }
        }
    }

    /// <summary>
    /// 用途：快速找到最近敌人（通过 EnemyRegistry）
    /// 如果你忘了放 EnemyRegistry，也不会崩：会退回到 FindObjectsOfType（仅用于兜底）
    /// </summary>
    private EnemyChase FindNearestEnemyFast()
    {
        if (EnemyRegistry.Instance != null)
            return EnemyRegistry.Instance.FindNearestEnemy(transform.position);

        // 兜底：避免你忘了放 EnemyRegistry 导致“完全不射击”
        // 但建议你把 EnemyRegistry 放进场景，否则敌人多时会卡
        EnemyChase[] enemies = FindObjectsOfType<EnemyChase>();
        if (enemies.Length == 0) return null;

        EnemyChase nearest = null;
        float bestSqrDist = float.MaxValue;
        Vector3 myPos = transform.position;

        for (int i = 0; i < enemies.Length; i++)
        {
            float sqrDist = (enemies[i].transform.position - myPos).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                nearest = enemies[i];
            }
        }

        return nearest;
    }

    /// <summary>
    /// 用途：提升射速（减少开火间隔 fireInterval）
    /// delta：每次升级减少多少秒
    /// minInterval：最小间隔，防止变成 0 导致疯狂刷子弹
    /// </summary>
    public void ImproveFireRate(float delta, float minInterval = 0.1f)
    {
        fireInterval = Mathf.Max(minInterval, fireInterval - Mathf.Abs(delta));
        Debug.Log($"FireInterval improved! Now = {fireInterval:0.00}s");
    }

    /// <summary>
    /// 用途：提升子弹伤害
    /// </summary>
    public void ImproveDamage(int add)
    {
        bulletDamage = Mathf.Max(1, bulletDamage + Mathf.Max(1, add));
        Debug.Log($"BulletDamage improved! Now = {bulletDamage}");
    }

    /// <summary>
    /// 用途：提升每次发射数量（多弹道）
    /// </summary>
    public void ImproveMultiShot(int add)
    {
        bulletsPerShot = Mathf.Clamp(bulletsPerShot + Mathf.Max(1, add), 1, 5);
        Debug.Log($"BulletsPerShot improved! Now = {bulletsPerShot}");
    }
}
