using UnityEngine;

/// <summary>
/// 用途：玩家升级系统（自动升级版）
/// 当前规则：
/// 1) 当 XP >= xpToNextLevel 时升级
/// 2) 升级会消耗 xpToNextLevel 点 XP
/// 3) 升级后提升射速（减少开火间隔）
/// 4) 下一次升级所需 XP 增加（越来越难）
/// </summary>
public class PlayerLevelSystem : MonoBehaviour
{
    [Header("引用：玩家经验组件")]
    [SerializeField] private PlayerXP playerXP;

    [Header("引用：自动射击组件（用于提升射速）")]
    [SerializeField] private PlayerAutoShooter shooter;

    [Header("当前等级（仅用于显示/调试）")]
    [SerializeField] private int level = 1;

    [Header("升到下一等级需要的 XP")]
    [SerializeField] private int xpToNextLevel = 5;

    [Header("升级界面（拖 UpgradePanel 上的 UpgradeUI 进来）")]
    [SerializeField] private UpgradeUI upgradeUI;

    /// <summary>
    /// 用途：给 UI 读取当前等级
    /// </summary>
    public int Level => level;

    /// <summary>
    /// 用途：给 UI 读取升级所需 XP（下一次升级门槛）
    /// </summary>
    public int XpToNextLevel => xpToNextLevel;

    private void Update()
    {
        if (playerXP == null || shooter == null) return;
        if (upgradeUI == null) return;

        // 如果升级面板正在显示，就先不处理（避免重复弹窗）
        if (upgradeUI.IsShowing) return;

        // 满足升级条件则弹窗
        if (playerXP.CurrentXP >= xpToNextLevel)
        {
            bool spent = playerXP.TrySpendXP(xpToNextLevel);
            if (!spent) return;

            level++;
            xpToNextLevel += 3;

            Debug.Log($"Level Up! Level={level}, NextXP={xpToNextLevel}");

            // 弹出升级界面（暂停游戏）
            upgradeUI.Show();
        }
    }
}
