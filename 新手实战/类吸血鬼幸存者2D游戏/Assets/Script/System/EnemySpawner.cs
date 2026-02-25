using System.Collections;
using UnityEngine;

/// <summary>
/// 用途：定时刷敌人（对象池版本）+ 难度曲线（时间越久怪越多）
///
/// 难度曲线做了什么：
/// 1) spawnInterval 会随时间逐步降低 => 刷怪越来越快
/// 2) enemiesPerSpawn 会随时间逐步增加 => 每次刷怪数量越来越多
/// 3) maxAliveEnemies 限制场上最多敌人数量 => 防止无限堆积导致卡死
///
/// 你需要在 Inspector 里绑定：
/// - Enemy Pool（场景里的 EnemyPool）
/// - Player（层级里的 Player）
///
/// 注意：如果你发现“刷不出来更多敌人”，通常是因为 EnemyPool 容量不够（Spawn 返回 null）
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("敌人对象池（把场景里的 EnemyPool 拖进来）")]
    [SerializeField] private EnemyPool enemyPool;

    [Header("玩家（用于围绕玩家刷怪）")]
    [SerializeField] private Transform player;

    [Header("刷怪距离（离玩家多远生成）")]
    [SerializeField] private float spawnDistance = 10f;

    // -------------------- 难度曲线参数（你主要调这里） --------------------

    [Header("初始刷怪间隔（秒）")]
    [SerializeField] private float startInterval = 1.2f;

    [Header("最小刷怪间隔（秒）（别太小，否则会很猛）")]
    [SerializeField] private float minInterval = 0.25f;

    [Header("每隔多少秒提升一次难度")]
    [SerializeField] private float difficultyStepSeconds = 10f;

    [Header("每次提升难度：间隔减少多少秒（刷怪更快）")]
    [SerializeField] private float intervalDecreasePerStep = 0.05f;

    [Header("初始每次刷怪数量")]
    [SerializeField] private int startEnemiesPerSpawn = 1;

    [Header("每次提升难度：每次刷怪数量增加多少")]
    [SerializeField] private int enemiesIncreasePerStep = 1;

    [Header("每次刷怪数量上限（避免一次刷太多）")]
    [SerializeField] private int maxEnemiesPerSpawn = 6;

    [Header("场上最多同时存在的敌人数（防卡死/控难度）")]
    [SerializeField] private int maxAliveEnemies = 40;

    // --------------------------------------------------------------------

    // 当前刷怪间隔/数量（运行时会变化）
    private float currentInterval;
    private int currentEnemiesPerSpawn;

    // 计时
    private float elapsed = 0f;
    private float nextDifficultyTime = 0f;

    private void Start()
    {
        // 初始化难度
        currentInterval = startInterval;
        currentEnemiesPerSpawn = Mathf.Max(1, startEnemiesPerSpawn);

        // 开始循环刷怪
        StartCoroutine(SpawnLoop());
    }

    /// <summary>
    /// 用途：循环刷怪（会受 Time.timeScale 影响）
    /// - 升级面板如果把 timeScale=0，刷怪会自动暂停（这是我们希望的）
    /// </summary>
    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            // 更新难度（基于“游戏进行时间”）
            UpdateDifficulty();

            // 刷怪
            SpawnWave();

            // 等待下一次
            yield return new WaitForSeconds(currentInterval);
        }
    }

    /// <summary>
    /// 用途：随时间提升难度
    /// 规则：每到 difficultyStepSeconds，就提升一次
    /// </summary>
    private void UpdateDifficulty()
    {
        elapsed += Time.deltaTime;

        if (elapsed < nextDifficultyTime) return;

        // 下次提升难度的时间点
        nextDifficultyTime = elapsed + difficultyStepSeconds;

        // 1) 刷怪间隔逐步变小
        currentInterval = Mathf.Max(minInterval, currentInterval - intervalDecreasePerStep);

        // 2) 每次刷怪数量逐步变多
        currentEnemiesPerSpawn = Mathf.Clamp(
            currentEnemiesPerSpawn + enemiesIncreasePerStep,
            1,
            maxEnemiesPerSpawn
        );

        // Debug.Log($"[Difficulty] interval={currentInterval:0.00}s, perSpawn={currentEnemiesPerSpawn}");
    }

    /// <summary>
    /// 用途：一次刷出一波敌人（数量 = currentEnemiesPerSpawn）
    /// 并且限制场上最多敌人 maxAliveEnemies
    /// </summary>
    private void SpawnWave()
    {
        if (enemyPool == null || player == null) return;

        // 这里用 EnemyRegistry 来统计场上敌人数量（你上一阶段已经加了）
        // 如果你没放 EnemyRegistry，这里就当不限制（但建议你放）
        if (EnemyRegistry.Instance != null)
        {
            // 简单做法：用 FindNearestEnemy 内部也会清理失活引用
            // 这里为了“只统计数量”，我们做一个轻量的限制方式：
            // 只要场上敌人超过上限，就不再刷
            int alive = CountAliveEnemiesRough();
            if (alive >= maxAliveEnemies) return;
        }

        for (int i = 0; i < currentEnemiesPerSpawn; i++)
        {
            Vector3 pos = GetRandomSpawnPosAroundPlayer();
            SpawnOne(pos);
        }
    }

    /// <summary>
    /// 用途：粗略统计场上敌人数
    /// 说明：为了少改 EnemyRegistry，这里用“遍历场上 EnemyChase”做一个保险统计。
    /// 如果你后面希望更快，我们可以给 EnemyRegistry 加一个 AliveCount 属性。
    /// </summary>
    private int CountAliveEnemiesRough()
    {
        // 敌人数量不大时足够用；后面我们再优化成 Registry 的 AliveCount
        return FindObjectsOfType<EnemyChase>().Length;
    }

    /// <summary>
    /// 用途：实际生成一个敌人（从对象池取）
    /// </summary>
    private void SpawnOne(Vector3 pos)
    {
        GameObject enemyObj = enemyPool.Spawn(pos, Quaternion.identity);
        if (enemyObj == null)
        {
            // 如果这里经常进来，说明 EnemyPool 容量不够，需要加大池子数量
            // Debug.LogWarning("EnemyPool is empty! Increase pool size.");
            return;
        }

        // 复用对象时：重新设置追踪目标
        EnemyChase chase = enemyObj.GetComponent<EnemyChase>();
        if (chase != null)
        {
            chase.SetTarget(player);
        }

        // EnemyHealth 如果你写了 OnEnable 重置血量，这里就不需要额外处理
    }

    /// <summary>
    /// 用途：在玩家周围随机一个点刷怪（圆环）
    /// </summary>
    private Vector3 GetRandomSpawnPosAroundPlayer()
    {
        Vector2 dir = Random.insideUnitCircle;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir = dir.normalized;

        Vector3 offset = (Vector3)(dir * spawnDistance);
        return player.position + offset;
    }
}
