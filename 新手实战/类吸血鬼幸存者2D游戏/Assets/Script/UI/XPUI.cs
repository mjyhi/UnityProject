using UnityEngine;
using TMPro;

/// <summary>
/// 用途：把玩家经验值显示到 UI 上（TextMeshPro）
/// - 绑定 playerXP：玩家身上的 PlayerXP
/// - 绑定 xpText：屏幕上的 XPText
/// </summary>
public class XPUI : MonoBehaviour
{
    [Header("玩家经验组件（拖 Player 或 PlayerXP）")]
    [SerializeField] private PlayerXP playerXP;

    [Header("显示文字（拖 XPText）")]
    [SerializeField] private TextMeshProUGUI xpText;

    private void Update()
    {
        if (playerXP == null || xpText == null) return;

        xpText.text = $"XP: {playerXP.CurrentXP}";
    }
}
