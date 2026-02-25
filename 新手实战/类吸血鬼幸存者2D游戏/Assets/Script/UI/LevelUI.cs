using UnityEngine;
using TMPro;

/// <summary>
/// 用途：在 UI 上显示玩家等级、下一次升级所需 XP、当前射击间隔
/// 绑定方式：
/// - levelSystem：拖 Player（或 PlayerLevelSystem 组件）
/// - shooter：拖 Player（或 PlayerAutoShooter 组件）
/// - text：拖 LevelText（TextMeshProUGUI）
/// </summary>
public class LevelUI : MonoBehaviour
{
    [Header("玩家升级系统（拖 Player 或 PlayerLevelSystem）")]
    [SerializeField] private PlayerLevelSystem levelSystem;

    [Header("玩家自动射击（拖 Player 或 PlayerAutoShooter）")]
    [SerializeField] private PlayerAutoShooter shooter;

    [Header("显示文本（拖 LevelText）")]
    [SerializeField] private TextMeshProUGUI text;

    private void Update()
    {
        // 防呆：没绑定就不更新，避免空引用
        if (levelSystem == null || shooter == null || text == null) return;

        // FireInterval：秒/发；转成每秒多少发更直观
        float interval = shooter.FireInterval;
        float shotsPerSecond = interval > 0f ? (1f / interval) : 0f;

        // 显示：等级 + 下一次升级所需XP + 当前射击间隔 + 每秒发射数
        text.text = $"LV: {levelSystem.Level}  Next: {levelSystem.XpToNextLevel}  " +
                    $"Interval: {interval:0.00}s  ({shotsPerSecond:0.0}/s)";
    }
}
