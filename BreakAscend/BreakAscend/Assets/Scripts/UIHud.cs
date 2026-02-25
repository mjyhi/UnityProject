// UIHud.cs
/// <summary>
/// 顶层 HUD 组件：负责显示资源、吐纳条、突破按钮以及纵向系统列表。
/// 通过事件监听 Wallet/IdleManager 等，保持界面与数据同步，同时提供 progressClickArea 等扩展点，方便后续主题或界面复用。
/// </summary>
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIHud : MonoBehaviour
{
    [InspectorName("配置")]
    public GameConfig config;
    [InspectorName("挂机管理器")]
    public IdleManager idle;
    [InspectorName("钱袋")]
    public Wallet wallet;
    [InspectorName("突破曲线")]
    public ProgressionManager prog;
    [InspectorName("解锁管理器")]
    public UnlockManager unlocks;
    [InspectorName("武学")]
    public MartialSystem martial;
    [InspectorName("斗技")]
    public BattleArtSystem battleArts;
    [InspectorName("异火")]
    public FlameSystem flame;
    [InspectorName("门派")]
    public SectSystem sect;
    [InspectorName("头衔")]
    public TitleSystem title;
    [InspectorName("传承系统")]
    public InheritanceSystem inheritanceSystem;

    [Header("界面文本")]
    [InspectorName("境界标题")]
    public TextMeshProUGUI txtRealm;
    [InspectorName("斗气数值")]
    public TextMeshProUGUI txtQi;
    [InspectorName("金钱数值")]
    public TextMeshProUGUI txtGold;
    [InspectorName("战斗力数值")]
    public TextMeshProUGUI txtPower;
    [InspectorName("吸纳/秒")]
    public TextMeshProUGUI txtQiPerSec;
    [InspectorName("金增/秒")]
    public TextMeshProUGUI txtGoldPerSec;
    [InspectorName("战增/秒")]
    public TextMeshProUGUI txtPowerPerSec;
    [InspectorName("突破消耗提示")]
    public TextMeshProUGUI txtNextCost;
    [InspectorName("吐纳进度文本")]
    public TextMeshProUGUI txtProgressValue;
    [InspectorName("吐纳描述/闭关")]
    public TextMeshProUGUI txtProgressDesc;
    [InspectorName("突破按钮文字")]
    public TextMeshProUGUI txtBreakButton;
    [InspectorName("破界按钮文字")]
    public TextMeshProUGUI txtBreakRealmButton;
    [InspectorName("纵向系统列表")]
    public FeatureListUI featureList;

    [Header("字体")]
    [InspectorName("界面字体")]
    public TMP_FontAsset hudFont;

    [Header("视觉元素")]
    [InspectorName("吐纳条填充")]
    public Image progressFill;

    [Header("主题配置")]
    [InspectorName("主题资源")]
    public HudThemeProfile theme;

    [Header("吐纳周期")]
    public float breathingCycleSeconds = 5f;

    [Header("按钮")]
    [InspectorName("突破按钮")]
    public Button btnBreakthrough;
    [InspectorName("破界按钮")]
    public Button btnBreakRealm;
    [InspectorName("破界提示文本")]
    public TextMeshProUGUI txtBreakRealmHint;
    [InspectorName("吐纳点击区域按钮")]
    public Button btnBreathCollect;
    [Header("文案")]
    [InspectorName("破界受限提示")]
    public string realmLockedHint = "天道不稳，请静待机缘！";
    [Header("吐纳行节点")]
    [InspectorName("吐纳点击区域")]
    public RectTransform progressClickArea;
    [Header("纵向系统扩展")]
    [Tooltip("用于 FeatureList 的额外 ISkillSystem（例如今后新增的异火/门派），避免运行期查找。")]
    [InspectorName("额外系统脚本")]
    public MonoBehaviour[] extraFeatureSkillSystems;

    private Image headerPanelImage;
    private Image statsPanelImage;
    private Image progressPanelImage;
    private Image featuresPanelImage;
    private Image progressBackgroundImage;
    private Outline headerOutline;
    private Outline statsOutline;
    private Outline progressOutline;
    private Outline featuresOutline;
    private Color breakRealmDefaultTextColor = Color.white;
    private Color breakRealmDefaultGraphicColor = Color.white;

    private float fallbackBreathTimer;
    private ISkillSystem[] cachedFeatureSkillSystems;
    private readonly List<(SkillSystemBase system, Action handler)> skillSubscriptions = new();

    /// <summary>
    /// 布局初始化：对齐文字、准备吐纳按钮等。Start 中才订阅事件。
    /// </summary>
    private void Awake()
    {
        CacheThemeTargets();
        if (theme && theme.font)
        {
            hudFont = theme.font;
        }
        if (txtBreakRealmButton) breakRealmDefaultTextColor = txtBreakRealmButton.color;
        if (btnBreakRealm && btnBreakRealm.targetGraphic)
        {
            breakRealmDefaultGraphicColor = btnBreakRealm.targetGraphic.color;
        }
        if (txtBreakRealmHint)
        {
            txtBreakRealmHint.gameObject.SetActive(false);
        }
        ApplyHudFont();
        SetupBreathCollectArea();
        ApplyThemeProfile();
    }

    private void Start()
    {
        btnBreakthrough.onClick.AddListener(() =>
        {
            if (idle) idle.OnBreakthroughButton();
            else prog.TryLevelUp(wallet);
        });
        if (btnBreakRealm) btnBreakRealm.onClick.AddListener(() => idle?.OnBreakthroughButton());
        if (btnBreathCollect) btnBreathCollect.onClick.AddListener(OnBreathCollectClicked);
        if (idle) idle.OnBreathChanged += UpdateBreathInfoText;

        wallet.OnChanged += Refresh;
        prog.OnProgressChanged += Refresh;
        SubscribeSkillSystem(martial);
        SubscribeSkillSystem(battleArts);
        SubscribeSkillSystem(flame);
        SubscribeSkillSystem(sect);
        SubscribeSkillSystem(title);
        SubscribeSkillSystem(inheritanceSystem);
        if (unlocks) unlocks.OnUnlocksChanged += Refresh;

        CacheFeatureSystems();
        if (featureList && prog != null)
        {
            featureList.Initialize(prog.CurrentRealm, prog, wallet, cachedFeatureSkillSystems);
            prog.OnRealmChanged += HandleRealmChanged;
        }

        UpdateBreathInfoText();
        Refresh();
    }

    private void OnDestroy()
    {
        if (idle) idle.OnBreathChanged -= UpdateBreathInfoText;
        if (prog != null) prog.OnRealmChanged -= HandleRealmChanged;
        foreach (var sub in skillSubscriptions)
        {
            if (sub.system)
            {
                sub.system.OnChanged -= sub.handler;
            }
        }
        skillSubscriptions.Clear();
    }

    private void Update()
    {
        UpdateBreathingCycle(Time.deltaTime);
    }

    private void ApplyHudFont()
    {
        if (!hudFont) return;

        SetFont(txtRealm);
        SetFont(txtQi);
        SetFont(txtGold);
        SetFont(txtPower);
        SetFont(txtQiPerSec);
        SetFont(txtGoldPerSec);
        SetFont(txtPowerPerSec);
        SetFont(txtNextCost);
        SetFont(txtProgressValue);
        SetFont(txtProgressDesc);
        SetFont(txtBreakButton);
        SetFont(txtBreakRealmButton);
        if (featureList && hudFont)
        {
            featureList.font = hudFont;
        }
    }

    private void SetFont(TextMeshProUGUI target)
    {
        if (target) target.font = hudFont;
    }

    private void SetupBreathCollectArea()
    {
        if (btnBreathCollect) return;

        Button target = null;
        if (progressClickArea) target = progressClickArea.GetComponent<Button>();
        if (!target && txtProgressValue)
        {
            target = txtProgressValue.GetComponent<Button>();
            if (!target) target = txtProgressValue.transform.parent?.GetComponent<Button>();
        }
        if (!target && txtProgressDesc)
        {
            target = txtProgressDesc.GetComponent<Button>();
            if (!target) target = txtProgressDesc.transform.parent?.GetComponent<Button>();
        }
        if (target)
        {
            btnBreathCollect = target;
        }
    }

    private void CacheThemeTargets()
    {
        headerPanelImage = ResolvePanelImage(txtRealm);
        statsPanelImage = ResolvePanelImage(txtQi);
        progressPanelImage = ResolvePanelImage(txtProgressValue);
        featuresPanelImage = featureList ? featureList.GetComponent<Image>() : null;

        headerOutline = GetOutline(headerPanelImage);
        statsOutline = GetOutline(statsPanelImage);
        progressOutline = GetOutline(progressPanelImage);
        featuresOutline = GetOutline(featuresPanelImage);

        if (progressFill)
        {
            var parent = progressFill.transform.parent;
            progressBackgroundImage = parent ? parent.GetComponent<Image>() : null;
        }
    }

    private static Image ResolvePanelImage(TextMeshProUGUI text)
    {
        if (!text) return null;
        return text.GetComponentInParent<Image>();
    }

    private static Outline GetOutline(Component component)
    {
        if (!component) return null;
        return component.GetComponent<Outline>();
    }

    private void ApplyThemeProfile()
    {
        if (!theme) return;

        ApplyTextColors();
        ApplyPanelStyles();
        ApplyProgressStyles();
        ApplyButtonTheme(btnBreakthrough, txtBreakButton);
        ApplyButtonTheme(btnBreakRealm, txtBreakRealmButton);
    }

    private void ApplyTextColors()
    {
        SetTextColor(theme.primaryTextColor, txtRealm, txtQi, txtGold, txtPower, txtProgressDesc);
        SetTextColor(theme.secondaryTextColor, txtQiPerSec, txtGoldPerSec, txtPowerPerSec);
        SetTextColor(theme.progressTextColor, txtProgressValue);
        SetTextColor(theme.buttonTextColor, txtBreakButton, txtBreakRealmButton);
        SetTextColor(theme.accentTextColor, txtNextCost);
    }

    private static void SetTextColor(Color color, params TextMeshProUGUI[] targets)
    {
        if (targets == null) return;
        foreach (var target in targets)
        {
            if (target) target.color = color;
        }
    }

    private void ApplyPanelStyles()
    {
        SetImageColor(theme.panelBackground, headerPanelImage, statsPanelImage, progressPanelImage);
        SetImageColor(theme.featureBackground, featuresPanelImage);
        SetOutline(theme.panelOutlineColor, theme.outlineDistance, headerOutline, statsOutline, progressOutline, featuresOutline);
    }

    private static void SetImageColor(Color color, params Image[] images)
    {
        if (images == null) return;
        foreach (var image in images)
        {
            if (image) image.color = color;
        }
    }

    private static void SetOutline(Color color, Vector2 distance, params Outline[] outlines)
    {
        if (outlines == null) return;
        foreach (var outline in outlines)
        {
            if (!outline) continue;
            outline.effectColor = color;
            outline.effectDistance = distance;
        }
    }

    private void ApplyProgressStyles()
    {
        if (progressBackgroundImage) progressBackgroundImage.color = theme.progressBackground;
        if (progressFill) progressFill.color = theme.progressFillColor;
    }

    private void ApplyButtonTheme(Button button, TextMeshProUGUI label)
    {
        if (!theme || !button) return;
        var colors = theme.BuildColorBlock(button.colors);
        button.colors = colors;
        if (button.targetGraphic) button.targetGraphic.color = theme.buttonNormalColor;
        if (label) label.color = theme.buttonTextColor;
        if (button == btnBreakRealm)
        {
            if (button.targetGraphic) breakRealmDefaultGraphicColor = button.targetGraphic.color;
            if (label) breakRealmDefaultTextColor = label.color;
        }
    }

    private void Refresh()
    {
        var realm = prog.CurrentRealm;
        string realmName = realm.displayName;
        string stageName = prog.GetStageDisplayName();
        string energyName = realm.energyDisplayName;

        txtRealm.text = $"{realmName} · {stageName} · {prog.SubLevel}层";
        txtQi.text = $"{energyName}：{Fmt(wallet.Qi)}";
        txtGold.text = $"金钱：{Fmt(wallet.Gold)}";
        txtPower.text = $"战斗力：{Fmt(wallet.Power)}";

        if (txtQiPerSec && idle) txtQiPerSec.text = $"吸纳：{FmtPerSec(idle.QiPerSec)}";
        if (txtGoldPerSec && idle) txtGoldPerSec.text = $"金增：{FmtPerSec(idle.GoldPerSec)}";
        if (txtPowerPerSec && idle) txtPowerPerSec.text = $"战增：{FmtPerSec(idle.PowerPerSec)}";

        double nextCostQi = prog.GetNextCostQi();

        txtNextCost.text = (prog.CanBreakRealm || prog.IsAtRealmCap) ? "已臻巅峰！" : $"消耗：{Fmt(nextCostQi)}";
        UpdateBreakButtons();
        UpdateBreathInfoText();
        UpdateBreathingCycle(0f);

        featureList?.Refresh();
    }

    /// <summary>
    /// 收集 HUD 需要展示的所有 ISkillSystem。
    /// 该方法将 GameRoot 上的默认系统与额外在 Inspector 指定的系统合并，
    /// 生成一个缓存数组以供 FeatureListUI 使用，从而避免运行期 FindObjectsOfType。
    /// </summary>
    /// <summary>
    /// 将武学/斗技以及额外系统整理为 ISkillSystem 列表供 FeatureList 使用，避免运行期 Find。
    /// </summary>
    private void CacheFeatureSystems()
    {
        var list = new List<ISkillSystem>();
        TryAddSkillSystem(martial, list);
        TryAddSkillSystem(battleArts, list);
        TryAddSkillSystem(flame, list);
        TryAddSkillSystemFromBehaviour(sect, list);
        TryAddSkillSystem(title, list);
        TryAddSkillSystem(inheritanceSystem, list);
        if (extraFeatureSkillSystems != null)
        {
            foreach (var behaviour in extraFeatureSkillSystems)
            {
                TryAddSkillSystemFromBehaviour(behaviour, list);
            }
        }
        cachedFeatureSkillSystems = list.ToArray();
    }

    private static void TryAddSkillSystem(ISkillSystem system, List<ISkillSystem> list)
    {
        if (system == null || list.Contains(system)) return;
        list.Add(system);
    }

    /// <summary>
    /// 某些系统并非直接暴露 ISkillSystem 字段，这里通过 MonoBehaviour 引用尝试加入。
    /// </summary>
    private static void TryAddSkillSystemFromBehaviour(MonoBehaviour behaviour, List<ISkillSystem> list)
    {
        if (!behaviour) return;
        if (behaviour is ISkillSystem system)
        {
            TryAddSkillSystem(system, list);
        }
    }

    private void HandleRealmChanged()
    {
        if (featureList && prog != null)
        {
            featureList.Initialize(prog.CurrentRealm, prog, wallet, cachedFeatureSkillSystems);
        }
    }

    private void SubscribeSkillSystem(SkillSystemBase system)
    {
        if (!system) return;
        void Handler()
        {
            featureList?.MarkSystemDirty(system);
            Refresh();
        }
        system.OnChanged += Handler;
        skillSubscriptions.Add((system, Handler));
    }

    private void UpdateBreakButtons()
    {
        bool canBreak = prog.CanBreakRealm;
        bool capped = prog.IsAtRealmCap;

        if (btnBreakthrough)
        {
            bool showBreak = !capped;
            btnBreakthrough.gameObject.SetActive(showBreak);
            btnBreakthrough.interactable = showBreak;
        }
        if (txtBreakButton) txtBreakButton.text = "突破";

        if (btnBreakRealm)
        {
            bool hasNextRealm = prog.HasNextRealm;
            bool showHeavenLock = !hasNextRealm && prog.IsAtRealmCap;

            if (showHeavenLock)
            {
                btnBreakRealm.gameObject.SetActive(false);
                btnBreakRealm.interactable = false;
                if (btnBreakRealm.targetGraphic)
                {
                    btnBreakRealm.targetGraphic.color = breakRealmDefaultGraphicColor;
                }
                if (txtBreakRealmButton)
                {
                    txtBreakRealmButton.text = "破界";
                    txtBreakRealmButton.color = breakRealmDefaultTextColor;
                }
                if (txtBreakRealmHint)
                {
                    txtBreakRealmHint.gameObject.SetActive(true);
                    txtBreakRealmHint.text = string.IsNullOrEmpty(realmLockedHint) ? "天道不稳，请静待机缘！" : realmLockedHint;
                    txtBreakRealmHint.color = Color.red;
                    txtBreakRealmHint.alignment = TextAlignmentOptions.MidlineRight;
                    txtBreakRealmHint.enableWordWrapping = true;
                }
            }
            else
            {
                bool show = hasNextRealm && canBreak;
                btnBreakRealm.gameObject.SetActive(show);
                btnBreakRealm.interactable = show;
                if (btnBreakRealm.targetGraphic)
                {
                    btnBreakRealm.targetGraphic.color = breakRealmDefaultGraphicColor;
                }
                if (txtBreakRealmButton)
                {
                    txtBreakRealmButton.text = "破界";
                    txtBreakRealmButton.color = breakRealmDefaultTextColor;
                }
                if (txtBreakRealmHint)
                {
                    txtBreakRealmHint.gameObject.SetActive(false);
                }
            }
        }
        else if (txtBreakRealmHint)
        {
            txtBreakRealmHint.gameObject.SetActive(false);
        }
    }

    private void UpdateBreathingCycle(float deltaTime)
    {
        if (!progressFill && !txtProgressValue) return;

        if (idle)
        {
            float seconds = Mathf.Max(0.1f, (float)idle.BreathCycleDuration);
            float timer = (float)idle.BreathProgressSeconds;
            if (txtProgressValue)
            {
                txtProgressValue.text = $"吐纳进度：{timer:F1} / {seconds:F1}秒";
            }
            if (progressFill)
            {
                progressFill.fillAmount = Mathf.Clamp01(timer / seconds);
            }
        }
        else
        {
            float seconds = Mathf.Max(0.1f, breathingCycleSeconds);
            if (deltaTime > 0f)
            {
                fallbackBreathTimer += deltaTime;
                while (fallbackBreathTimer >= seconds)
                {
                    fallbackBreathTimer -= seconds;
                }
            }

            if (txtProgressValue)
            {
                txtProgressValue.text = $"吐纳进度：{fallbackBreathTimer:F1} / {seconds:F1}秒";
            }
            if (progressFill)
            {
                progressFill.fillAmount = Mathf.Clamp01(fallbackBreathTimer / seconds);
            }
        }
    }

    private static string Fmt(double v)
    {
        if (v < 1000) return v.ToString("F0");
        if (v < 1_000_000) return (v / 1000d).ToString("F2") + "K";
        if (v < 1_000_000_000) return (v / 1_000_000d).ToString("F2") + "M";
        if (v < 1_000_000_000_000) return (v / 1_000_000_000d).ToString("F2") + "B";
        return v.ToString("E2");
    }

    private static string FmtPerSec(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return "--";
        if (Math.Abs(v) < 1) return v.ToString("F2");
        return Fmt(v);
    }

    private static string FmtPct(double pct)
    {
        return (pct * 100d).ToString("F2") + "%";
    }

    private static string FormatDuration(double seconds)
    {
        if (seconds <= 0.5f) return "0秒";
        var span = TimeSpan.FromSeconds(seconds);
        if (span.TotalHours >= 24d)
        {
            int days = span.Days;
            int hours = span.Hours;
            return $"{days}天{hours:D2}时{span.Minutes:D2}分{span.Seconds:D2}秒";
        }
        if (span.TotalHours >= 1d)
        {
            int hours = (int)span.TotalHours;
            return $"{hours}时{span.Minutes:D2}分{span.Seconds:D2}秒";
        }
        if (span.Minutes > 0)
        {
            return $"{span.Minutes}分{span.Seconds:D2}秒";
        }
        return $"{Math.Max(0, span.Seconds)}秒";
    }

    private void UpdateBreathInfoText()
    {
        if (!txtProgressDesc) return;

        if (idle)
        {
            double stored = Math.Max(0d, idle.StoredSeconds);
            txtProgressDesc.text = $"闭关：{FormatDuration(stored)}";
        }
        else
        {
            txtProgressDesc.text = "闭关：--";
        }
    }

    private void OnBreathCollectClicked()
    {
        idle?.CollectBreath();
    }

}
