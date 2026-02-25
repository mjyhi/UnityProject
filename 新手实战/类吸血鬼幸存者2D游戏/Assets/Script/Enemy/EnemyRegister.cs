using UnityEngine;

/// <summary>
/// 用途：敌人启用/禁用时，自动加入/移出 EnemyRegistry（适配对象池复用）
/// 挂载位置：Enemy.prefab 上
/// </summary>
[RequireComponent(typeof(EnemyChase))]
public class EnemyRegister : MonoBehaviour
{
    private EnemyChase enemyChase;

    private void Awake()
    {
        enemyChase = GetComponent<EnemyChase>();
    }

    private void OnEnable()
    {
        // 用途：对象池取出（激活）时注册
        if (EnemyRegistry.Instance != null)
            EnemyRegistry.Instance.Register(enemyChase);
    }

    private void OnDisable()
    {
        // 用途：对象池回收（失活）时注销
        if (EnemyRegistry.Instance != null)
            EnemyRegistry.Instance.Unregister(enemyChase);
    }
}
