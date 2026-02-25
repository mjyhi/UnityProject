using UnityEngine;

/// <summary>
/// 用途：管理玩家经验（XP）
/// - AddXP(amount)：拾取经验球时调用
/// - 当前先打印日志验证；下一步再接“升级/加属性”
/// </summary>
public class PlayerXP : MonoBehaviour
{
    [Header("当前经验值")]
    [SerializeField] private int currentXP = 0;

    public int CurrentXP => currentXP;

    /// <summary>
    /// 用途：增加经验
    /// </summary>
    public void AddXP(int amount)
    {
        int add = Mathf.Max(1, amount);
        currentXP += add;

        Debug.Log($"XP +{add}, total = {currentXP}");
    }

    public bool TrySpendXP(int amount)
    {
        int cost = Mathf.Max(0, amount);
        if (currentXP < cost) return false;

        currentXP -= cost;
        return true;
    }

}
