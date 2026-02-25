using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 用途：管理游戏状态（至少包含：GameOver 显示与重开）
/// 为什么要有 GameManager：
/// - 把“UI显示、输入重开、游戏状态”集中管理，避免散落在多个脚本里
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("玩家血量组件（拖 Player 进来）")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("GameOver 文本（拖 GameOverText 进来）")]
    [SerializeField] private TextMeshProUGUI gameOverText;

    private bool isGameOver = false;

    private void Start()
    {
        // 开局确保 GameOver 文本隐藏
        if (gameOverText != null)
            gameOverText.gameObject.SetActive(false);
    }

    private void Update()
    {
        // 1) 检测死亡：只触发一次
        if (!isGameOver && playerHealth != null && playerHealth.CurrentHP <= 0)
        {
            OnGameOver();
        }

        // 2) GameOver 状态下按 R 重开
        if (isGameOver && Input.GetKeyDown(KeyCode.R))
        {
            Restart();
        }
    }

    /// <summary>
    /// 用途：进入 GameOver 状态（显示 UI、冻结时间等）
    /// </summary>
    private void OnGameOver()
    {
        isGameOver = true;

        if (gameOverText != null)
            gameOverText.gameObject.SetActive(true);

        // 可选：停掉整个游戏时间（敌人也停止）
        // 如果你更想让敌人还能动，就把这行注释掉
        Time.timeScale = 0f;
    }

    /// <summary>
    /// 用途：重开当前场景
    /// 注意：如果 Time.timeScale 被你停为 0，重开前要恢复为 1
    /// </summary>
    private void Restart()
    {
        Time.timeScale = 1f;

        // 重载当前激活场景
        Scene current = SceneManager.GetActiveScene();
        SceneManager.LoadScene(current.name);
    }
}
