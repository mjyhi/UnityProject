using UnityEngine;
using System.Collections;

/// <summary>
/// 用途：控制子弹运动与生命周期
/// 关键改动：
/// - Start() 里就安排 Destroy，保证子弹一定会消失（避免无限堆积卡死）
/// - Init(direction) 只负责设置飞行方向和速度
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float lifeTime = 2f;
    [Header("子弹伤害")]
    [SerializeField] private int damage = 1;

    private Rigidbody2D rb;

    // 用途：子弹需要知道回收到哪个池子
    private BulletPool pool;

    /// <summary>
    /// 用途：由外部（射击器）设置子弹伤害
    /// </summary>
    public void SetDamage(int newDamage)
    {
        damage = Mathf.Max(1, newDamage);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pool = FindObjectOfType<BulletPool>();
    }

    private Coroutine lifeCoroutine;

    private void OnEnable()
    {
        // 用途：每次被取出（激活）时，重新启动生命周期计时
        if (lifeCoroutine != null) StopCoroutine(lifeCoroutine);
        lifeCoroutine = StartCoroutine(LifeTimer());
    }

    private void OnDisable()
    {
        // 用途：回收时清理物理状态，避免下次复用残留速度
        if (rb != null) rb.velocity = Vector2.zero;
    }

    /// <summary>
    /// 用途：由外部（射击器）初始化子弹飞行方向
    /// 说明：对象池复用时，子弹速度被清零，所以每次 Spawn 后都要调用 Init
    /// </summary>
    public void Init(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        rb.velocity = direction.normalized * speed;
    }

    private IEnumerator LifeTimer()
    {
        yield return new WaitForSeconds(lifeTime);

        // 用途：超时回收
        if (pool != null) pool.Despawn(gameObject);
        else Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 忽略玩家
        if (other.GetComponent<PlayerHealth>() != null)
            return;

        // 如果碰到敌人：先扣血，再销毁子弹
        EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.TakeDamage(damage); // 子弹伤害先固定为 1
            if (pool != null) pool.Despawn(gameObject);
            else Destroy(gameObject);
            return;
        }
    }
}
