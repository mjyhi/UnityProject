using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 用途：子弹对象池（复用 Bullet，减少 Instantiate/Destroy 造成的卡顿）
/// 使用方式：
/// 1) 场景里创建一个空物体 BulletPool，挂这个脚本
/// 2) 把 Bullet.prefab 拖到 bulletPrefab
/// 3) PlayerAutoShooter 发射子弹时：调用 pool.Spawn(...)
/// 4) Bullet 碰撞/超时后：调用 pool.Despawn(gameObject)
/// </summary>
public class BulletPool : MonoBehaviour
{
    [Header("要池化的子弹预制体（Bullet.prefab）")]
    [SerializeField] private GameObject bulletPrefab;

    [Header("预创建数量（开局先准备多少颗）")]
    [SerializeField] private int prewarmCount = 30;

    [Header("池子最大容量（防止无限增长）")]
    [SerializeField] private int maxCount = 200;

    // 空闲队列：存放没在用的子弹
    private readonly Queue<GameObject> pool = new Queue<GameObject>();

    private void Awake()
    {
        // 预热：提前生成一批子弹，避免开局第一波抖动
        for (int i = 0; i < prewarmCount; i++)
        {
            GameObject obj = CreateNew();
            Despawn(obj);
        }
    }

    /// <summary>
    /// 用途：生成（取出）一颗子弹
    /// </summary>
    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        GameObject obj = null;

        if (pool.Count > 0)
        {
            obj = pool.Dequeue();
        }
        else
        {
            // 池子不够就新建（如果没超过 maxCount）
            if (TotalCount() < maxCount)
                obj = CreateNew();
            else
                return null; // 超上限就不再生成（保护性能）
        }

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        return obj;
    }

    /// <summary>
    /// 用途：回收一颗子弹
    /// </summary>
    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        obj.SetActive(false);
        obj.transform.SetParent(transform);

        // 已经很多了就直接销毁（避免池子无限大）
        if (pool.Count >= maxCount)
        {
            Destroy(obj);
            return;
        }

        pool.Enqueue(obj);
    }

    private GameObject CreateNew()
    {
        GameObject obj = Instantiate(bulletPrefab, transform);
        return obj;
    }

    private int TotalCount()
    {
        // 粗略估计：池内 + 子物体数量
        // transform.childCount 包含池内和活跃的，所以这里用 childCount 即可
        return transform.childCount;
    }
}
