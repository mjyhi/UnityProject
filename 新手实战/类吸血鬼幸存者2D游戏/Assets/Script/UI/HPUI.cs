using UnityEngine;
using TMPro;

/// <summary>
/// 用途：把玩家血量显示到屏幕 UI 上（TextMeshPro）
/// 做法：
/// - 在 Inspector 里绑定 playerHealth（玩家身上的 PlayerHealth）
/// - 在 Inspector 里绑定 hpText（TextMeshProUGUI）
/// - 每帧刷新文字内容
/// </summary>
public class HPUI : MonoBehaviour
{
    [Header("玩家血量组件（把 Player 拖进来或直接拖 PlayerHealth）")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("显示文字（把 HPText 拖进来）")]
    [SerializeField] private TextMeshProUGUI hpText;

    private void Update()
    {
        // 防呆：没绑定就不刷新，避免空引用报错
        if (playerHealth == null || hpText == null) return;

        // 更新显示：HP: 当前/最大
        hpText.text = $"HP: {playerHealth.CurrentHP}/{playerHealth.MaxHP}";
    }
}
