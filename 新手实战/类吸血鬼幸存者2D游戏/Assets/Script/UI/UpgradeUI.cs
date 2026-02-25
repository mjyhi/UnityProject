using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 用途：升级选择界面（暂停游戏、选择升级、应用升级）
/// 当前这一版：
/// - Fire Rate +：真实生效（调用 PlayerAutoShooter.ImproveFireRate）
/// - 另外两个按钮：先打印 TODO（下一步再实现伤害、多弹道）
/// </summary>
public class UpgradeUI : MonoBehaviour
{
    [Header("面板根对象（就是 UpgradePanel 本身）")]
    [SerializeField] private GameObject panel;

    [Header("三个按钮（从层级拖过来）")]
    [SerializeField] private Button btnFireRate;
    [SerializeField] private Button btnDamage;
    [SerializeField] private Button btnMultiShot;

    [Header("引用：玩家自动射击（用于提升射速）")]
    [SerializeField] private PlayerAutoShooter shooter;

    // 防止重复弹窗
    private bool isShowing = false;

    private void Awake()
    {
        // 防呆：如果 panel 没拖，默认用自己
        if (panel == null) panel = gameObject;

        // 开局隐藏
        panel.SetActive(false);

        // 绑定按钮点击事件
        if (btnFireRate != null) btnFireRate.onClick.AddListener(OnChooseFireRate);
        if (btnDamage != null) btnDamage.onClick.AddListener(OnChooseDamage);
        if (btnMultiShot != null) btnMultiShot.onClick.AddListener(OnChooseMultiShot);
    }

    /// <summary>
    /// 用途：显示升级面板并暂停游戏
    /// </summary>
    public void Show()
    {
        if (isShowing) return;

        isShowing = true;
        panel.SetActive(true);

        // 暂停游戏（UI 仍可点击）
        Time.timeScale = 0f;
    }

    /// <summary>
    /// 用途：隐藏升级面板并恢复游戏
    /// </summary>
    private void Hide()
    {
        isShowing = false;
        panel.SetActive(false);

        Time.timeScale = 1f;
    }

    // ========= 三个选项 =========

    /// <summary>
    /// 真实升级：提升射速（减少发射间隔）
    /// </summary>
    private void OnChooseFireRate()
    {
        if (shooter != null)
        {
            // 每次升级减少 0.08 秒（你可改大/改小）
            shooter.ImproveFireRate(0.08f, 0.1f);
        }
        Hide();
    }

    /// <summary>
    /// 占位：下一步我们实现“子弹伤害+”
    /// </summary>
    private void OnChooseDamage()
    {
        if (shooter != null)
        {
            shooter.ImproveDamage(1);
        }
        Hide();
    }

    private void OnChooseMultiShot()
    {
        if (shooter != null)
        {
            shooter.ImproveMultiShot(1); // 1->2->3...
        }
        Hide();
    }


    /// <summary>
    /// 对外只读：是否正在显示升级面板
    /// </summary>
    public bool IsShowing => isShowing;

}
