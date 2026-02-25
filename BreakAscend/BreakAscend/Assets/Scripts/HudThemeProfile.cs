using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 描述 HUD 主题风格的 ScriptableObject。
/// 通过集中管理字体、颜色等参数，可一键切换整体样式。
/// </summary>
[CreateAssetMenu(menuName = "HUD/Hud Theme Profile", fileName = "HudThemeProfile")]
public class HudThemeProfile : ScriptableObject
{
    [Header("Typography")]
    public TMP_FontAsset font;
    [Tooltip("标题、资源等主要文字颜色")]
    public Color primaryTextColor = Color.white;
    [Tooltip("吸纳/金增/战增等次要文字颜色")]
    public Color secondaryTextColor = new(0.82f, 0.86f, 0.94f, 1f);
    [Tooltip("吐纳进度、闭关等强调文字颜色")]
    public Color progressTextColor = Color.white;
    [Tooltip("突破/破界按钮文字颜色")]
    public Color buttonTextColor = Color.white;
    [Tooltip("消耗/提示文字颜色")]
    public Color accentTextColor = new(0.96f, 0.86f, 0.65f, 1f);

    [Header("Panels")]
    public Color panelBackground = new(0f, 0f, 0f, 0.38f);
    public Color featureBackground = new(0f, 0f, 0f, 0.32f);
    public Color panelOutlineColor = new(1f, 1f, 1f, 0.2f);
    public Vector2 outlineDistance = new(2f, -2f);

    [Header("Progress Bar")]
    public Color progressBackground = new(0f, 0f, 0f, 0.45f);
    public Color progressFillColor = new(0.45f, 0.78f, 1f, 0.8f);

    [Header("Buttons")]
    public Color buttonNormalColor = new(0.82f, 0.82f, 0.82f, 1f);
    public Color buttonHighlightedColor = Color.white;
    public Color buttonPressedColor = new(0.68f, 0.68f, 0.68f, 1f);
    public Color buttonDisabledColor = new(0.32f, 0.32f, 0.32f, 0.6f);

    /// <summary>
    /// 生成匹配按钮状态的 ColorBlock。
    /// </summary>
    public ColorBlock BuildColorBlock(ColorBlock source)
    {
        source.normalColor = buttonNormalColor;
        source.highlightedColor = buttonHighlightedColor;
        source.selectedColor = buttonHighlightedColor;
        source.pressedColor = buttonPressedColor;
        source.disabledColor = buttonDisabledColor;
        return source;
    }
}
