// FeatureListUI.cs
/// <summary>
/// 纵向系统列表：根据 RealmDefinition 构建多个折叠面板，每个条目可展示技能升级信息。
/// 通过显式注入的 ISkillSystem 获取数据，支持在编辑器中预览（inspectorSkillSystems）。
/// </summary>
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FeatureListUI : MonoBehaviour
{
    [SerializeField] private float scrollSensitivity = 25f;
    [SerializeField, Tooltip("可在编辑器里直接指定的技能系统引用，方便预览以及减少运行期查找")]
    private MonoBehaviour[] inspectorSkillSystems;

    private class FeaturePanelRuntime
    {
        public GameObject root;
        public RealmFeatureDefinition definition;
        public Button headerButton;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI arrowText;
        public TextMeshProUGUI unlockText;
        public RectTransform contentRoot;
        public bool expanded;
        public bool pendingRefresh;
        public readonly List<FeatureEntryRuntime> entries = new();
    }

    private class FeatureEntryRuntime
    {
        public GameObject root;
        public RealmFeatureEntryDefinition definition;
        public TextMeshProUGUI introText;
        public TextMeshProUGUI effectText;
        public TextMeshProUGUI statusText;
        public TextMeshProUGUI costText;
        public Button upgradeButton;
        public string skillId;
        public ISkillSystem skillSystem;
        public FeaturePanelRuntime parent;
    }

    public TMP_FontAsset font;

    private readonly List<FeaturePanelRuntime> panels = new();
    private RealmDefinition realm;
    private RealmDefinition builtRealmDefinition;
    private IProgressionProvider prog;
    private Wallet wallet;
    private readonly List<ISkillSystem> skillSystems = new();
    private readonly Dictionary<ISkillSystem, List<FeaturePanelRuntime>> systemToPanels = new();

    #if UNITY_EDITOR
    [Header("Editor Preview")]
    [SerializeField] private bool previewInEditor = false;
    [SerializeField] private GameConfig previewGameConfig;
    [SerializeField] private int previewRealmIndex;
    [SerializeField] private int previewStageIndex;
    [SerializeField] private int previewSubLevel = 1;
    #endif

    private void Awake()
    {
        var selfImage = GetComponent<Image>();
        if (selfImage) selfImage.raycastTarget = false;
        EnsureScrollContainer();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!previewInEditor || Application.isPlaying) return;
        if (!previewGameConfig) return;

        previewRealmIndex = Mathf.Clamp(previewRealmIndex, 0, Mathf.Max(0, previewGameConfig.realms?.Length ?? 1) - 1);
        previewStageIndex = Mathf.Clamp(previewStageIndex, 0, RealmDefinition.SublevelsPerStage - 1);
        previewSubLevel = Mathf.Clamp(previewSubLevel, 1, RealmDefinition.SublevelsPerStage);

        var realmDef = previewGameConfig.GetRealm(previewRealmIndex);
        var previewProg = new PreviewProgressionProvider(realmDef, previewStageIndex, previewSubLevel);

        builtRealmDefinition = null;
        Initialize(realmDef, previewProg, null);
    }
#endif

    /// <summary>
    /// 由 UIHud 调用：注入当前界面配置与技能系统，必要时重建面板，否则复用并刷新数据。
    /// </summary>
    public void Initialize(RealmDefinition realmDefinition, IProgressionProvider progression, Wallet playerWallet, params ISkillSystem[] systems)
    {
        realm = realmDefinition;
        prog = progression;
        wallet = playerWallet;
        skillSystems.Clear();
        AppendSkillSystems(systems);
        AppendInspectorSystems();

        bool needRebuild = builtRealmDefinition != realmDefinition || panels.Count == 0;
        if (needRebuild)
        {
            BuildPanels();
            builtRealmDefinition = realmDefinition;
        }
        else
        {
            InvalidateEntrySkillCache();
        }

        Refresh();
    }

    public void Refresh()
    {
        if (realm == null || prog == null) return;

        foreach (var panel in panels)
        {
            if (!panel.definition.Equals(null))
            {
                bool forceEntries = panel.expanded && panel.pendingRefresh;
                UpdatePanel(panel, forceEntries);
            }
        }
    }

    public void MarkSystemDirty(ISkillSystem system)
    {
        if (system == null) return;
        if (!systemToPanels.TryGetValue(system, out var list)) return;
        foreach (var panel in list)
        {
            if (panel == null) continue;
            panel.pendingRefresh = true;
            if (panel.expanded)
            {
                UpdatePanel(panel, true);
            }
        }
    }

    /// <summary>
    /// Adds each system to内部缓存，确保不会重复。
    /// 在 Initialize 时先处理调用方传入的 params，再追加 Inspector 指定的引用。
    /// </summary>
    private void AppendSkillSystems(IEnumerable<ISkillSystem> systems)
    {
        if (systems == null) return;
        foreach (var system in systems)
        {
            if (system == null) continue;
            if (!skillSystems.Contains(system))
            {
                skillSystems.Add(system);
            }
        }
    }

    /// <summary>
    /// 注入编辑器手动指定的 ISkillSystem。
    /// 这允许在未运行游戏时也能预览面板结构。
    /// </summary>
    private void AppendInspectorSystems()
    {
        if (inspectorSkillSystems == null) return;
        foreach (var behaviour in inspectorSkillSystems)
        {
            if (!behaviour) continue;
            if (behaviour is ISkillSystem sys)
            {
                AppendSkillSystems(new[] { sys });
            }
#if UNITY_EDITOR
            else
            {
                Debug.LogWarning($"[FeatureListUI] {behaviour.name} 未实现 ISkillSystem，已忽略。", behaviour);
            }
#endif
        }
    }

    private ISkillSystem FindSystem(string skillId)
    {
        if (string.IsNullOrEmpty(skillId)) return null;
        foreach (var system in skillSystems)
        {
            if (system == null) continue;
            try
            {
                if (system.ContainsSkill(skillId))
                    return system;
            }
            catch (Exception)
            {
                // 某些系统尚未初始化时可能抛异常，忽略并继续尝试下一个
            }
        }
        return null;
    }

    private void RegisterSystemForEntry(FeatureEntryRuntime entry)
    {
        if (entry?.skillSystem == null || entry.parent == null) return;
        if (!systemToPanels.TryGetValue(entry.skillSystem, out var list))
        {
            list = new List<FeaturePanelRuntime>();
            systemToPanels[entry.skillSystem] = list;
        }
        if (!list.Contains(entry.parent))
        {
            list.Add(entry.parent);
        }
    }

    private void EnsureSkillSystem(FeatureEntryRuntime runtime)
    {
        if (runtime == null || runtime.skillSystem != null) return;
        if (string.IsNullOrEmpty(runtime.skillId)) return;
        runtime.skillSystem = FindSystem(runtime.skillId);
        RegisterSystemForEntry(runtime);
        if (runtime.skillSystem == null && runtime.upgradeButton)
        {
            runtime.upgradeButton.gameObject.SetActive(false);
        }
    }

    private void TryUpgradeSkill(FeatureEntryRuntime runtime)
    {
        if (runtime == null || wallet == null) return;
        EnsureSkillSystem(runtime);
        if (runtime.skillSystem == null || string.IsNullOrEmpty(runtime.skillId)) return;
        if (runtime.skillSystem.TryUpgradeSkill(runtime.skillId, wallet))
        {
            Refresh();
        }
    }

    private void EnsureScrollContainer()
    {
        if (!Application.isPlaying) return;

        var rect = transform as RectTransform;
        if (!rect) return;
        if (IsAlreadyWrapped(rect)) return;

        var parent = rect.parent as RectTransform;
        if (!parent) return;

        CreateScrollWrapper(rect, parent);
    }

    private static bool IsAlreadyWrapped(RectTransform rect)
    {
        var scrollRects = rect.GetComponentsInParent<ScrollRect>(true);
        foreach (var scroll in scrollRects)
        {
            if (scroll.content == rect)
                return true;
        }
        return false;
    }

    private void CreateScrollWrapper(RectTransform content, RectTransform originalParent)
    {
        int siblingIndex = content.GetSiblingIndex();

        var containerGO = new GameObject(content.name + "_Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        var containerRect = containerGO.GetComponent<RectTransform>();
        CopyRect(content, containerRect);
        containerRect.SetParent(originalParent, false);
        containerRect.SetSiblingIndex(siblingIndex);

        var containerImage = containerGO.GetComponent<Image>();
        containerImage.color = new Color(1f, 1f, 1f, 0f);
        containerImage.raycastTarget = false;

        var viewportGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        var viewportRect = viewportGO.GetComponent<RectTransform>();
        viewportRect.SetParent(containerRect, false);
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        var viewportImage = viewportGO.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;

        content.SetParent(viewportRect, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        EnsureContentFitter(content);

        var scrollbarGO = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        var scrollbarRect = scrollbarGO.GetComponent<RectTransform>();
        scrollbarRect.SetParent(containerRect, false);
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(12f, 0f);
        scrollbarRect.offsetMin = new Vector2(-16f, 4f);
        scrollbarRect.offsetMax = new Vector2(-4f, -4f);
        var scrollbarImage = scrollbarGO.GetComponent<Image>();
        scrollbarImage.color = new Color(1f, 1f, 1f, 0.05f);

        var handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        var handleRect = handleGO.GetComponent<RectTransform>();
        handleRect.SetParent(scrollbarRect, false);
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = new Vector2(0f, 4f);
        handleRect.offsetMax = new Vector2(0f, -4f);
        var handleImage = handleGO.GetComponent<Image>();
        handleImage.color = new Color(1f, 1f, 1f, 0.6f);

        var scrollbar = scrollbarGO.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;

        viewportRect.offsetMax = new Vector2(-18f, 0f);

        var scrollRect = containerGO.GetComponent<ScrollRect>();
        scrollRect.viewport = viewportRect;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = scrollSensitivity;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = -6f;

        var originalLayout = content.GetComponent<LayoutElement>();
        if (originalLayout)
        {
            var clone = containerGO.AddComponent<LayoutElement>();
            clone.minWidth = originalLayout.minWidth;
            clone.minHeight = originalLayout.minHeight;
            clone.preferredWidth = originalLayout.preferredWidth;
            clone.preferredHeight = originalLayout.preferredHeight;
            clone.flexibleWidth = originalLayout.flexibleWidth;
            clone.flexibleHeight = originalLayout.flexibleHeight;
            clone.layoutPriority = originalLayout.layoutPriority;
        }
    }

    private static void CopyRect(RectTransform source, RectTransform target)
    {
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition = source.anchoredPosition;
        target.localScale = source.localScale;
    }

    private static void EnsureContentFitter(RectTransform content)
    {
        if (!content) return;
        var fitter = content.GetComponent<ContentSizeFitter>();
        if (!fitter)
        {
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        }
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void BuildPanels()
    {
        panels.Clear();
        systemToPanels.Clear();
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        if (realm?.featureDefinitions == null || realm.featureDefinitions.Length == 0)
            return;

        foreach (var def in realm.featureDefinitions)
        {
            panels.Add(CreatePanel(def));
        }
    }

    /// <summary>
    /// 当额外注入的 ISkillSystem 发生变化时，需要清空 runtime 缓存，
    /// 以便下一次 Refresh 能重新匹配到新的系统实例。
    /// </summary>
    private void InvalidateEntrySkillCache()
    {
        systemToPanels.Clear();
        foreach (var panel in panels)
        {
            if (panel?.entries == null) continue;
            foreach (var entry in panel.entries)
            {
                if (entry != null)
                {
                    entry.skillSystem = null;
                }
            }
        }
    }

    private FeaturePanelRuntime CreatePanel(RealmFeatureDefinition def)
    {
        var panelGO = new GameObject($"Feature_{def.displayName}", typeof(RectTransform), typeof(Image));
        panelGO.transform.SetParent(transform, false);
        var rect = panelGO.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(900f, 0f);
        var image = panelGO.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.32f);
        image.raycastTarget = false;
        var outline = panelGO.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.15f);
        outline.effectDistance = new Vector2(2f, -2f);

        var layout = panelGO.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.padding = new RectOffset(20, 20, 16, 16);
        layout.spacing = 10f;
        var fitter = panelGO.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var header = CreateHeader(panelGO.transform, def.displayName, out var arrowText);
        var unlockText = CreateText(panelGO.transform, "UnlockText", "未解锁", 24, TextAlignmentOptions.MidlineLeft);
        unlockText.color = new Color(0.9f, 0.9f, 0.9f, 0.85f);

        var content = CreateContent(panelGO.transform);
        content.gameObject.SetActive(false);

        var runtime = new FeaturePanelRuntime
        {
            root = panelGO,
            definition = def,
            headerButton = header,
            titleText = header.GetComponentInChildren<TextMeshProUGUI>(),
            arrowText = arrowText,
            unlockText = unlockText,
            contentRoot = content,
            expanded = false
        };

        foreach (var entry in def.entries)
        {
            var entryRuntime = CreateEntry(content, entry);
            if (entryRuntime != null)
            {
                entryRuntime.parent = runtime;
                runtime.entries.Add(entryRuntime);
            }
        }

        header.onClick.AddListener(() =>
        {
            runtime.expanded = !runtime.expanded;
            UpdatePanel(runtime, true);
        });

        UpdatePanel(runtime);
        return runtime;
    }

    private Button CreateHeader(Transform parent, string label, out TextMeshProUGUI arrow)
    {
        var go = new GameObject("Header", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.12f);
        image.raycastTarget = true;
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 100f);
        var element = go.GetComponent<LayoutElement>();
        element.minHeight = 100f;
        element.preferredHeight = 100f;

        var text = CreateText(go.transform, "Label", label, 30, TextAlignmentOptions.MidlineLeft);
        text.rectTransform.offsetMin = new Vector2(36, 0);
        text.rectTransform.offsetMax = new Vector2(-36, 0);

        arrow = CreateText(go.transform, "Arrow", "<", 32, TextAlignmentOptions.Center);
        arrow.rectTransform.anchorMin = new Vector2(1f, 0f);
        arrow.rectTransform.anchorMax = new Vector2(1f, 1f);
        arrow.rectTransform.pivot = new Vector2(1f, 0.5f);
        arrow.rectTransform.sizeDelta = new Vector2(32, 0);
        arrow.rectTransform.anchoredPosition = new Vector2(-12f, 0f);

        return go.GetComponent<Button>();
    }

    private RectTransform CreateContent(Transform parent)
    {
        var go = new GameObject("Content", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        var layout = go.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 8f;
        layout.padding = new RectOffset(10, 10, 0, 0);
        return rect;
    }

    private FeatureEntryRuntime CreateEntry(Transform parent, RealmFeatureEntryDefinition entry)
    {
        var row = new GameObject(entry.name, typeof(RectTransform), typeof(Image));
        row.transform.SetParent(parent, false);
        var bg = row.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.05f);
        bg.raycastTarget = false;
        var layout = row.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 6f;
        layout.padding = new RectOffset(16, 16, 12, 12);
        var rowFitter = row.AddComponent<ContentSizeFitter>();
        rowFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        rowFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var top = new GameObject("Top", typeof(RectTransform));
        top.transform.SetParent(row.transform, false);
        var topLayout = top.AddComponent<HorizontalLayoutGroup>();
        topLayout.childControlHeight = false;
        topLayout.childForceExpandWidth = false;
        topLayout.childForceExpandHeight = false;
        topLayout.spacing = 12f;
        topLayout.childAlignment = TextAnchor.MiddleLeft;
        topLayout.padding = new RectOffset(0, 12, 0, 0);
        var topFitter = top.AddComponent<ContentSizeFitter>();
        topFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        topFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var topElement = top.AddComponent<LayoutElement>();
        topElement.minHeight = 48f;
        topElement.preferredHeight = 48f;

        var infoText = CreateText(top.transform, "Info", entry.name, 28, TextAlignmentOptions.MidlineLeft);
        infoText.enableWordWrapping = false;
        infoText.rectTransform.sizeDelta = new Vector2(520, 42);
        var infoElement = infoText.gameObject.AddComponent<LayoutElement>();
        infoElement.flexibleWidth = 1f;
        infoElement.minHeight = 42f;
        infoText.margin = new Vector4(0, 0, 12, 0);

        var btn = CreateButton(top.transform, "UpgradeBtn", "升级");
        btn.interactable = false;
        btn.gameObject.SetActive(false);
        var btnLayout = btn.GetComponent<RectTransform>();
        btnLayout.sizeDelta = new Vector2(160f, 60f);
        btnLayout.pivot = new Vector2(1f, 0.5f);
        var btnElement = btn.gameObject.AddComponent<LayoutElement>();
        btnElement.minWidth = 160f;
        btnElement.preferredWidth = 160f;
        btnElement.flexibleWidth = 0f;
        btnElement.minHeight = 60f;
        btnElement.preferredHeight = 60f;

        var upgradeText = CreateText(row.transform, "Cost", entry.costHint, 22, TextAlignmentOptions.MidlineLeft);
        upgradeText.enableWordWrapping = false;
        upgradeText.margin = new Vector4(0, -2, 0, 0);

        var descText = CreateText(row.transform, "Desc", entry.effect, 22, TextAlignmentOptions.MidlineLeft);
        descText.enableWordWrapping = true;
        descText.margin = new Vector4(0, -4, 0, 0);
        descText.overflowMode = TextOverflowModes.Ellipsis;
        descText.maxVisibleLines = 1;

        var currentText = CreateText(row.transform, "Current", "当前：--", 20, TextAlignmentOptions.MidlineLeft);
        currentText.enableWordWrapping = true;
        currentText.margin = new Vector4(0, -6, 0, 0);

        var runtime = new FeatureEntryRuntime
        {
            root = row,
            definition = entry,
            introText = descText,
            effectText = currentText,
            statusText = infoText,
            costText = upgradeText,
            upgradeButton = btn,
            skillId = entry.skillId,
            skillSystem = null
        };
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => TryUpgradeSkill(runtime));

        return runtime;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        if (font) tmp.font = font;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateButton(Transform parent, string name, string label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(160, 60);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.85f, 0.85f, 0.85f, 0.3f);

        var text = CreateText(go.transform, "Label", label, 24, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        return go.GetComponent<Button>();
    }

    private void UpdatePanel(FeaturePanelRuntime panel, bool forceEntryRefresh = false)
    {
        if (panel.definition == null) return;

        bool unlocked = prog.HasReached(panel.definition.unlockStageIndex, panel.definition.unlockSubLevel);
        if (panel.root) panel.root.SetActive(unlocked);
        if (!unlocked) return;

        if (panel.unlockText)
        {
            panel.unlockText.gameObject.SetActive(false);
        }
        if (panel.contentRoot) panel.contentRoot.gameObject.SetActive(panel.expanded);
        if (panel.arrowText) panel.arrowText.text = panel.expanded ? "v" : "<";

        if (panel.entries != null)
        {
            if (panel.expanded || forceEntryRefresh)
            {
                foreach (var entry in panel.entries)
                {
                    UpdateEntry(entry, unlocked);
                }
                panel.pendingRefresh = false;
            }
            else
            {
                panel.pendingRefresh = true;
            }
        }
    }

    private void UpdateEntry(FeatureEntryRuntime runtime, bool panelUnlocked)
    {
        if (runtime == null) return;
        EnsureSkillSystem(runtime);

        bool hasSkill = runtime.skillSystem != null && !string.IsNullOrEmpty(runtime.skillId);
        bool entryUnlocked = panelUnlocked && IsEntryUnlocked(runtime.definition);

        if (runtime.root) runtime.root.SetActive(entryUnlocked);
        if (!entryUnlocked) return;

        if (runtime.introText)
        {
            runtime.introText.gameObject.SetActive(!hasSkill && !string.IsNullOrEmpty(runtime.definition?.effect));
            if (!hasSkill)
            {
                runtime.introText.text = runtime.definition?.effect ?? "";
            }
        }

        if (!hasSkill)
        {
            if (runtime.statusText) runtime.statusText.text = runtime.definition.effect;
            if (runtime.costText) runtime.costText.text = runtime.definition.costHint;
            if (runtime.effectText) runtime.effectText.text = "";
            if (runtime.introText)
            {
                runtime.introText.gameObject.SetActive(!string.IsNullOrEmpty(runtime.definition.effect));
                runtime.introText.text = runtime.definition.effect;
            }
            if (runtime.upgradeButton)
            {
                runtime.upgradeButton.interactable = false;
                runtime.upgradeButton.gameObject.SetActive(false);
            }
            return;
        }

        MartialSkillInfo info = runtime.skillSystem.GetSkillInfo(runtime.skillId);
        if (info.definition == null)
        {
            if (runtime.statusText) runtime.statusText.text = "配置缺失";
            if (runtime.effectText) runtime.effectText.text = runtime.definition.effect;
            if (runtime.upgradeButton)
            {
                runtime.upgradeButton.interactable = false;
                runtime.upgradeButton.gameObject.SetActive(false);
            }
            return;
        }

        if (runtime.statusText) runtime.statusText.text = BuildHeaderLine(info);
        if (runtime.costText) runtime.costText.text = BuildCostLine(info);
        string combinedDesc = CombineDescription(runtime.definition?.effect, info.definition?.description);
        if (runtime.introText) runtime.introText.gameObject.SetActive(false);
        if (runtime.effectText) runtime.effectText.text = BuildCurrentLine(info, combinedDesc);

        if (runtime.upgradeButton)
        {
            bool canUpgrade = wallet != null &&
                              info.level < info.maxLevel &&
                              wallet.Gold >= info.nextCost.gold &&
                              wallet.Qi >= info.nextCost.qi;
            runtime.upgradeButton.gameObject.SetActive(true);
            runtime.upgradeButton.interactable = canUpgrade;
            var label = runtime.upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label)
            {
                label.text = info.level >= info.maxLevel ? "<color=#FF5A5A>满级</color>" : "升级";
            }
        }
    }

    private string BuildHeaderLine(MartialSkillInfo info)
    {
        if (info.definition == null) return "--";
        string levelText = $"Lv{info.level}/{info.maxLevel}";
        if (info.level >= info.maxLevel)
        {
            return $"{info.definition.displayName} {WrapGreen(levelText)}  {WrapRed("已满级")}";
        }
        string costValues = $"{Fmt(info.nextCost.qi)}斗气 & {Fmt(info.nextCost.gold)}金币";
        return $"{info.definition.displayName} {WrapGreen(levelText)}";
    }

    private string BuildCostLine(MartialSkillInfo info)
    {
        if (info.definition == null) return "";
        if (info.level >= info.maxLevel) return "";
        string costValues = $"{Fmt(info.nextCost.qi)}斗气 & {Fmt(info.nextCost.gold)}金币";
        return $"升级消耗：{WrapGreen(costValues)}";
    }

    private static string CombineDescription(string entryEffect, string defDescription)
    {
        if (string.IsNullOrEmpty(entryEffect)) return defDescription ?? "";
        if (string.IsNullOrEmpty(defDescription)) return entryEffect;
        return $"{entryEffect} {defDescription}";
    }

    private string BuildCurrentLine(MartialSkillInfo info, string overrideDescription = null)
    {
        string desc = overrideDescription ?? info.definition?.description ?? "";
        string current = $"当前加成：{FormatBonus(info.totalBonus)}";
        if (string.IsNullOrEmpty(desc)) return current;
        return $"{desc}\n{current}";
    }

    private string FormatBonus(MartialSkillBonus bonus)
    {
        var parts = new List<string>();
        if (Math.Abs(bonus.qiPct) > 1e-6)
        {
            string pct = $"+{FmtPct(bonus.qiPct)}";
            parts.Add($"吸纳 {WrapGreen(pct)}");
        }
        if (Math.Abs(bonus.goldPct) > 1e-6)
        {
            string pct = $"+{FmtPct(bonus.goldPct)}";
            parts.Add($"金钱 {WrapGreen(pct)}");
        }
        if (Math.Abs(bonus.powerPct) > 1e-6)
        {
            string pct = $"+{FmtPct(bonus.powerPct)}";
            parts.Add($"战斗力 {WrapGreen(pct)}");
        }

        if (parts.Count == 0) return "暂未提供收益";
        return string.Join("  ", parts);
    }

    private bool IsEntryUnlocked(RealmFeatureEntryDefinition def)
    {
        if (def == null) return true;
        if (def.unlockStageIndex < 0) return true;
        if (prog == null) return false;
        int sub = Mathf.Max(1, def.unlockSubLevel);
        return prog.HasReached(def.unlockStageIndex, sub);
    }

    private string BuildUnlockHint(RealmFeatureEntryDefinition def)
    {
        if (def == null || def.unlockStageIndex < 0 || realm == null) return string.Empty;
        string stageName = realm.GetStageName(def.unlockStageIndex);
        int sub = Mathf.Max(1, def.unlockSubLevel);
        return $"需达到 {stageName} · {sub}层";
    }

    private static string WrapGreen(string text)
    {
        return $"<color=#4AE16D>{text}</color>";
    }

    private static string WrapRed(string text)
    {
        return $"<color=#FF5A5A>{text}</color>";
    }

    private static string Fmt(double value)
    {
        double abs = Math.Abs(value);
        if (abs < 1) return value.ToString("F2");
        if (abs < 1_000) return value.ToString("F0");
        if (abs < 1_000_000) return (value / 1_000d).ToString("F2") + "K";
        if (abs < 1_000_000_000) return (value / 1_000_000d).ToString("F2") + "M";
        return value.ToString("E2");
    }

    private static string FmtPct(double value)
    {
        return (value * 100d).ToString("F2") + "%";
    }

#if UNITY_EDITOR
    private class PreviewProgressionProvider : IProgressionProvider
    {
        public int StageIndex { get; }
        public int SubLevel { get; }
        public RealmDefinition CurrentRealm { get; }

        public PreviewProgressionProvider(RealmDefinition realm, int stageIndex, int subLevel)
        {
            CurrentRealm = realm;
            StageIndex = Mathf.Clamp(stageIndex, 0, RealmDefinition.SublevelsPerStage - 1);
            SubLevel = Mathf.Clamp(subLevel, 1, RealmDefinition.SublevelsPerStage);
        }

        public bool HasReached(int targetStageIndex, int targetSubLevel)
        {
            if (StageIndex > targetStageIndex) return true;
            if (StageIndex < targetStageIndex) return false;
            return SubLevel >= Mathf.Max(1, targetSubLevel);
        }
    }
#endif
}
