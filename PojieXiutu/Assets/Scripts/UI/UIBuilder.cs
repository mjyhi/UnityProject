using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UIBuilder
{
    private static readonly Color PanelColor = new Color(0.08f, 0.08f, 0.1f, 0.85f);
    private static readonly Color PanelAltColor = new Color(0.12f, 0.12f, 0.16f, 0.85f);
    private static readonly Color ButtonColor = new Color(0.2f, 0.2f, 0.26f, 0.9f);
    private static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

    public static UIHud BuildOrGet()
    {
        var existingHud = Object.FindObjectOfType<UIHud>();
        if (existingHud != null)
        {
            EnsureGameplayFeatures(existingHud);
            EnsureStickyHeader(existingHud);
            return existingHud;
        }

        EnsureEventSystem();

        var prefabHud = TrySpawnFromPrefab();
        if (prefabHud != null)
        {
            EnsureGameplayFeatures(prefabHud);
            EnsureStickyHeader(prefabHud);
            return prefabHud;
        }

        var root = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        var rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        var hud = root.AddComponent<UIHud>();

        const float gap = 12f;
        const float systemHeight = 100f;
        const float realmHeight = 120f;
        const float resourceHeight = 320f;
        const float harvestHeight = 120f;
        const float moduleHeight = 180f;
        const float referenceHeight = 1920f;

        var fixedTotal = systemHeight + realmHeight + resourceHeight + harvestHeight + moduleHeight + gap * 5f;
        var gameplayHeight = Mathf.Max(300f, referenceHeight - fixedTotal);

        float yOffset = 0f;
        var systemBar = CreateSection(rootRect, "SystemBar", systemHeight, ref yOffset, gap, PanelColor);
        var realmBar = CreateSection(rootRect, "RealmBar", realmHeight, ref yOffset, gap, PanelAltColor);
        var resourceBar = CreateSection(rootRect, "ResourceBar", resourceHeight, ref yOffset, gap, PanelColor);
        var harvestBar = CreateSection(rootRect, "HarvestBar", harvestHeight, ref yOffset, gap, PanelAltColor);
        var gameplayBar = CreateSection(rootRect, "GameplayBar", gameplayHeight, ref yOffset, gap, PanelColor);
        var moduleBar = CreateSection(rootRect, "ModuleBar", moduleHeight, ref yOffset, 0f, PanelAltColor);

        BuildSystemBar(systemBar, hud);
        BuildRealmBar(realmBar, hud);
        BuildResourceBar(resourceBar, hud);
        BuildHarvestBar(harvestBar, hud);
        BuildGameplayBar(gameplayBar, hud);
        BuildModuleBar(moduleBar);
        EnsureGameplayFeatures(hud);
        EnsureStickyHeader(hud);

        return hud;
    }

    private static UIHud TrySpawnFromPrefab()
    {
        var prefab = Resources.Load<GameObject>("PJXT_UIRoot");
        if (prefab == null)
        {
            return null;
        }

        var instance = Object.Instantiate(prefab);
        instance.name = "UIRoot";
        return instance.GetComponent<UIHud>();
    }

    private static RectTransform CreateSection(RectTransform parent, string name, float height, ref float yOffset, float gapAfter, Color color)
    {
        var section = CreateRect(name, parent);
        section.anchorMin = new Vector2(0f, 1f);
        section.anchorMax = new Vector2(1f, 1f);
        section.pivot = new Vector2(0.5f, 1f);
        section.sizeDelta = new Vector2(0f, height);
        section.anchoredPosition = new Vector2(0f, -yOffset);
        yOffset += height + gapAfter;

        var image = section.gameObject.AddComponent<Image>();
        image.color = color;

        return section;
    }

    private static void BuildSystemBar(RectTransform parent, UIHud hud)
    {
        var mailButton = CreateButton("MailButton", parent, "邮箱", new Vector2(140f, 60f));
        AnchorLeft(mailButton.GetComponent<RectTransform>(), 20f);

        var settingsButton = CreateButton("SettingsButton", parent, "设置", new Vector2(160f, 60f));
        AnchorRight(settingsButton.GetComponent<RectTransform>(), 20f);

        var playerId = CreateText("PlayerId", parent, "UID：本地", 22, TextAnchor.MiddleCenter);
        AnchorCenter(playerId.rectTransform, 0f, 12f);
        hud.txtPlayerId = playerId;

        var timeStatus = CreateText("TimeStatus", parent, "时间同步：同步中", 18, TextAnchor.MiddleCenter);
        AnchorCenter(timeStatus.rectTransform, 0f, -18f);
        hud.txtTimeStatus = timeStatus;
    }

    private static void BuildRealmBar(RectTransform parent, UIHud hud)
    {
        var realmText = CreateText("RealmText", parent, "人界·炼气1层·0年", 26, TextAnchor.MiddleCenter);
        AnchorCenter(realmText.rectTransform, 0f, 0f);
        hud.txtRealm = realmText;
    }

    private static void BuildResourceBar(RectTransform parent, UIHud hud)
    {
        var rowTop = CreateRow(parent, "ResourceRowTop", 0.66f, 1f);
        var rowMid = CreateRow(parent, "ResourceRowMid", 0.33f, 0.66f);
        var rowBot = CreateRow(parent, "ResourceRowBot", 0f, 0.33f);

        var qiText = CreateText("QiText", rowTop, "修为：0", 24, TextAnchor.MiddleLeft);
        AnchorLeft(qiText.rectTransform, 24f);
        hud.txtQi = qiText;

        var stoneText = CreateText("StoneText", rowTop, "灵石：0", 24, TextAnchor.MiddleRight);
        AnchorRight(stoneText.rectTransform, 24f);
        hud.txtStone = stoneText;

        var qiRate = CreateText("QiRate", rowMid, "吸纳：0.0/s", 22, TextAnchor.MiddleLeft);
        AnchorLeft(qiRate.rectTransform, 24f);
        hud.txtQiRate = qiRate;

        var stoneRate = CreateText("StoneRate", rowMid, "提炼：0.0/s", 22, TextAnchor.MiddleRight);
        AnchorRight(stoneRate.rectTransform, 24f);
        hud.txtStoneRate = stoneRate;

        var breakButton = CreateButton("BreakButton", rowBot, "突破", new Vector2(200f, 64f));
        AnchorLeft(breakButton.GetComponent<RectTransform>(), 24f);
        hud.btnBreak = breakButton;

        var pojieButton = CreateButton("PojieButton", rowBot, "破界", new Vector2(200f, 64f));
        AnchorRight(pojieButton.GetComponent<RectTransform>(), 24f);
        pojieButton.interactable = false;
        hud.btnPojie = pojieButton;

        var breakCost = CreateText("BreakCost", rowBot, "突破消耗：0", 20, TextAnchor.MiddleCenter);
        AnchorCenter(breakCost.rectTransform, 0f, 0f);
        hud.txtBreakCost = breakCost;
    }

    private static void BuildHarvestBar(RectTransform parent, UIHud hud)
    {
        var storedText = CreateText("StoredText", parent, "已存：修为 0 / 灵石 0", 20, TextAnchor.MiddleLeft);
        AnchorLeft(storedText.rectTransform, 24f);
        hud.txtStored = storedText;

        var collectButton = CreateButton("CollectButton", parent, "收菜", new Vector2(200f, 64f));
        AnchorCenter(collectButton.GetComponent<RectTransform>(), 0f, 0f);
        hud.btnCollect = collectButton;

        var retreatText = CreateText("RetreatText", parent, "闭关天数：0", 20, TextAnchor.MiddleRight);
        AnchorRight(retreatText.rectTransform, 24f);
        hud.txtRetreatTime = retreatText;
    }

    private static void BuildGameplayBar(RectTransform parent, UIHud hud)
    {
        var scrollRoot = CreateRect("FeatureScroll", parent);
        scrollRoot.anchorMin = new Vector2(0f, 0f);
        scrollRoot.anchorMax = new Vector2(1f, 1f);
        scrollRoot.offsetMin = new Vector2(20f, 20f);
        scrollRoot.offsetMax = new Vector2(-20f, -20f);

        var scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();

        var viewport = CreateRect("Viewport", scrollRoot);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = Vector2.zero;

        var viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.15f);
        var mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0f, 0f);
        content.offsetMax = new Vector2(0f, 0f);

        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 12f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = content;
        scrollRect.viewport = viewport;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;

        BuildGongfaSection(content);

        // 武学模块已移除（避免遮挡与重复）。
    }

    private static void BuildModuleBar(RectTransform parent)
    {
        var left = CreateButton("ModuleLeft", parent, "主界", new Vector2(160f, 60f));
        AnchorLeft(left.GetComponent<RectTransform>(), 40f);

        var center = CreateButton("ModuleCenter", parent, "模块", new Vector2(200f, 60f));
        AnchorCenter(center.GetComponent<RectTransform>(), 0f, 0f);

        var right = CreateButton("ModuleRight", parent, "更多", new Vector2(160f, 60f));
        AnchorRight(right.GetComponent<RectTransform>(), 40f);
    }

    private static void EnsureGameplayFeatures(UIHud hud)
    {
        if (hud == null)
        {
            return;
        }

        var content = FindGameplayContent(hud.transform);
        if (content == null)
        {
            return;
        }

        if (content.GetComponentInChildren<GongfaPanel>(true) != null)
        {
            return;
        }

        BuildGongfaSection(content);
    }

    private static void EnsureStickyHeader(UIHud hud)
    {
        if (hud == null)
        {
            return;
        }

        var gameplay = FindDescendant(hud.transform, "GameplayBar");
        if (gameplay == null)
        {
            return;
        }

        var scrollRect = gameplay.GetComponentInChildren<ScrollRect>(true);
        if (scrollRect == null || scrollRect.viewport == null)
        {
            return;
        }

        var viewport = scrollRect.viewport;
        var sticky = viewport.Find("StickyHeader");
        StickyHeaderController controller;
        RectTransform stickyRect;
        Text stickyTitle = null;
        Text stickyState = null;
        Button stickyButton;

        if (sticky == null)
        {
            stickyRect = CreateRect("StickyHeader", viewport);
            stickyRect.anchorMin = new Vector2(0f, 1f);
            stickyRect.anchorMax = new Vector2(1f, 1f);
            stickyRect.pivot = new Vector2(0.5f, 1f);
            stickyRect.anchoredPosition = Vector2.zero;
            stickyRect.sizeDelta = new Vector2(0f, GetStickyHeaderHeight(scrollRect));
            stickyRect.SetAsLastSibling();

            var image = stickyRect.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.2f);

            var layout = stickyRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 10, 10);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            stickyButton = stickyRect.gameObject.AddComponent<Button>();
            stickyButton.targetGraphic = image;

            stickyTitle = CreateText("StickyTitle", stickyRect, "功法", 30, TextAnchor.MiddleLeft);
            var titleLayout = stickyTitle.gameObject.AddComponent<LayoutElement>();
            titleLayout.flexibleWidth = 1f;

            stickyState = CreateText("StickyState", stickyRect, "收起", 30, TextAnchor.MiddleRight);
            var stateLayout = stickyState.gameObject.AddComponent<LayoutElement>();
            stateLayout.minWidth = 80f;

            ApplyStickyStyle(scrollRect.content, image, stickyTitle, stickyState, stickyRect);

            controller = stickyRect.gameObject.AddComponent<StickyHeaderController>();
            controller.Initialize(scrollRect, stickyRect, stickyTitle, stickyState, stickyButton);
        }
        else
        {
            stickyRect = sticky.GetComponent<RectTransform>();
            controller = sticky.GetComponent<StickyHeaderController>();
            if (controller == null)
            {
                controller = sticky.gameObject.AddComponent<StickyHeaderController>();
            }

            var titleTransform = sticky.Find("StickyTitle");
            if (titleTransform != null)
            {
                stickyTitle = titleTransform.GetComponent<Text>();
            }

            var stateTransform = sticky.Find("StickyState");
            if (stateTransform != null)
            {
                stickyState = stateTransform.GetComponent<Text>();
            }

            stickyButton = sticky.GetComponent<Button>();
            controller.Initialize(scrollRect, stickyRect, stickyTitle, stickyState, stickyButton);
        }

        controller.RefreshSources();
        EnsureStickySpacer(scrollRect, stickyRect);
    }

    private static RectTransform FindGameplayContent(Transform root)
    {
        var gameplay = FindDescendant(root, "GameplayBar");
        if (gameplay == null)
        {
            return null;
        }

        var content = gameplay.Find("FeatureScroll/Viewport/Content");
        if (content != null)
        {
            return content.GetComponent<RectTransform>();
        }

        var fallback = FindDescendant(gameplay, "Content");
        return fallback != null ? fallback.GetComponent<RectTransform>() : null;
    }

    private static float GetStickyHeaderHeight(ScrollRect scrollRect)
    {
        if (scrollRect == null || scrollRect.content == null)
        {
            return 80f;
        }

        var source = FindFirstStickySource(scrollRect.content);
        if (source != null && source.HeaderRect != null)
        {
            var height = source.HeaderRect.rect.height;
            if (height > 0f)
            {
                return height;
            }
        }

        return 80f;
    }

    private static void ApplyStickyStyle(Transform content, Image stickyImage, Text stickyTitle, Text stickyState, RectTransform stickyRect)
    {
        var source = FindFirstStickySource(content);
        if (source == null)
        {
            return;
        }

        if (source.HeaderButton != null)
        {
            var sourceImage = source.HeaderButton.GetComponent<Image>();
            if (sourceImage != null && stickyImage != null)
            {
                stickyImage.color = sourceImage.color;
            }
        }

        if (source.HeaderTitle != null && stickyTitle != null)
        {
            CopyTextStyle(stickyTitle, source.HeaderTitle);
        }

        if (source.HeaderState != null && stickyState != null)
        {
            CopyTextStyle(stickyState, source.HeaderState);
        }

        if (source.HeaderRect != null && stickyRect != null)
        {
            var height = source.HeaderRect.rect.height;
            if (height > 0f)
            {
                stickyRect.sizeDelta = new Vector2(stickyRect.sizeDelta.x, height);
            }
        }
    }

    private static IStickyHeaderSource FindFirstStickySource(Transform content)
    {
        if (content == null)
        {
            return null;
        }

        var behaviours = content.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (var behaviour in behaviours)
        {
            if (behaviour is IStickyHeaderSource source && source.HeaderRect != null)
            {
                return source;
            }
        }

        return null;
    }

    private static void CopyTextStyle(Text target, Text source)
    {
        target.font = source.font;
        target.fontSize = source.fontSize;
        target.fontStyle = source.fontStyle;
        target.color = source.color;
        target.alignment = source.alignment;
        target.lineSpacing = source.lineSpacing;
        target.supportRichText = source.supportRichText;
    }

    private static void EnsureStickySpacer(ScrollRect scrollRect, RectTransform stickyRect)
    {
        if (scrollRect == null || scrollRect.content == null || stickyRect == null)
        {
            return;
        }

        var spacer = scrollRect.content.Find("StickyHeaderSpacer");
        RectTransform spacerRect;
        LayoutElement spacerLayout;

        if (spacer == null)
        {
            spacerRect = CreateRect("StickyHeaderSpacer", scrollRect.content);
            spacerRect.SetAsFirstSibling();
            spacerLayout = spacerRect.gameObject.AddComponent<LayoutElement>();
            spacerLayout.flexibleHeight = 0f;
            spacerLayout.minHeight = 0f;
        }
        else
        {
            spacerRect = spacer.GetComponent<RectTransform>();
            spacerLayout = spacer.GetComponent<LayoutElement>();
            if (spacerLayout == null)
            {
                spacerLayout = spacer.gameObject.AddComponent<LayoutElement>();
                spacerLayout.flexibleHeight = 0f;
                spacerLayout.minHeight = 0f;
            }
        }

        spacerLayout.preferredHeight = stickyRect.rect.height > 0f ? stickyRect.rect.height : 80f;
    }

    private static Transform FindDescendant(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
            {
                return child;
            }

            var found = FindDescendant(child, name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private static void BuildGongfaSection(RectTransform content)
    {
        if (content == null)
        {
            return;
        }

        var section = CreateRect("GongfaSection", content);
        var sectionLayout = section.gameObject.AddComponent<VerticalLayoutGroup>();
        sectionLayout.padding = new RectOffset(16, 16, 12, 12);
        sectionLayout.spacing = 10f;
        sectionLayout.childControlHeight = true;
        sectionLayout.childControlWidth = true;
        sectionLayout.childForceExpandHeight = false;
        sectionLayout.childForceExpandWidth = true;

        var sectionFitter = section.gameObject.AddComponent<ContentSizeFitter>();
        sectionFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var header = CreateRect("GongfaHeader", section);
        var headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        headerLayout.padding = new RectOffset(20, 20, 10, 10);
        headerLayout.spacing = 10f;
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        var headerElement = header.gameObject.AddComponent<LayoutElement>();
        headerElement.preferredHeight = 80f;

        var headerImage = header.gameObject.AddComponent<Image>();
        headerImage.color = new Color(0f, 0f, 0f, 0.2f);

        var headerButton = header.gameObject.AddComponent<Button>();
        headerButton.targetGraphic = headerImage;

        var title = CreateText("GongfaTitle", header, "功法", 30, TextAnchor.MiddleLeft);
        var titleLayout = title.gameObject.AddComponent<LayoutElement>();
        titleLayout.flexibleWidth = 1f;

        var state = CreateText("GongfaState", header, "收起", 30, TextAnchor.MiddleRight);
        var stateLayout = state.gameObject.AddComponent<LayoutElement>();
        stateLayout.minWidth = 80f;

        var listRoot = CreateRect("GongfaList", section);
        var listLayout = listRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        listLayout.spacing = 12f;
        listLayout.childControlHeight = true;
        listLayout.childControlWidth = true;
        listLayout.childForceExpandHeight = false;
        listLayout.childForceExpandWidth = true;

        var listFitter = listRoot.gameObject.AddComponent<ContentSizeFitter>();
        listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var template = BuildGongfaItemTemplate(listRoot);
        template.gameObject.SetActive(false);

        var panel = section.gameObject.AddComponent<GongfaPanel>();
        panel.headerButton = headerButton;
        panel.headerTitle = title;
        panel.headerState = state;
        panel.listRoot = listRoot;
        panel.itemTemplate = template;
    }

    private static GongfaItemView BuildGongfaItemTemplate(RectTransform parent)
    {
        var item = CreateRect("GongfaItemTemplate", parent);
        var itemImage = item.gameObject.AddComponent<Image>();
        itemImage.color = new Color(0f, 0f, 0f, 0.2f);

        var itemLayout = item.gameObject.AddComponent<LayoutElement>();
        itemLayout.preferredHeight = 200f;

        var title = CreateText("Title", item, "功法 0/10", 30, TextAnchor.UpperLeft);
        title.rectTransform.anchorMin = new Vector2(0f, 0.6f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.offsetMin = new Vector2(20f, 0f);
        title.rectTransform.offsetMax = new Vector2(-200f, -8f);

        var upgradeButton = CreateButton("UpgradeButton", item, "升级", new Vector2(160f, 60f));
        var upgradeLabel = upgradeButton.GetComponentInChildren<Text>();
        if (upgradeLabel != null)
        {
            upgradeLabel.fontSize = 30;
        }
        var upgradeRect = upgradeButton.GetComponent<RectTransform>();
        upgradeRect.anchorMin = new Vector2(1f, 0.6f);
        upgradeRect.anchorMax = new Vector2(1f, 1f);
        upgradeRect.pivot = new Vector2(1f, 0.5f);
        upgradeRect.anchoredPosition = new Vector2(-20f, -10f);

        var desc = CreateText("Desc", item, "功法描述", 24, TextAnchor.UpperLeft);
        desc.rectTransform.anchorMin = new Vector2(0f, 0.2f);
        desc.rectTransform.anchorMax = new Vector2(1f, 0.6f);
        desc.rectTransform.offsetMin = new Vector2(20f, 0f);
        desc.rectTransform.offsetMax = new Vector2(-200f, -6f);

        var cost = CreateText("Cost", item, "升级消耗：0修为，0灵石", 30, TextAnchor.LowerLeft);
        cost.rectTransform.anchorMin = new Vector2(0f, 0f);
        cost.rectTransform.anchorMax = new Vector2(0.65f, 0.2f);
        cost.rectTransform.offsetMin = new Vector2(20f, 0f);
        cost.rectTransform.offsetMax = new Vector2(-10f, 0f);

        var bonus = CreateText("Bonus", item, "当前增益：0%吸纳", 30, TextAnchor.LowerRight);
        bonus.rectTransform.anchorMin = new Vector2(0.65f, 0f);
        bonus.rectTransform.anchorMax = new Vector2(1f, 0.2f);
        bonus.rectTransform.offsetMin = new Vector2(10f, 0f);
        bonus.rectTransform.offsetMax = new Vector2(-20f, 0f);

        var view = item.gameObject.AddComponent<GongfaItemView>();
        view.txtTitle = title;
        view.txtDesc = desc;
        view.txtCost = cost;
        view.txtBonus = bonus;
        view.btnUpgrade = upgradeButton;
        return view;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    private static Text CreateText(string name, Transform parent, string text, int size, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;

        var label = go.AddComponent<Text>();
        label.font = GetDefaultFont();
        label.fontSize = size;
        label.color = TextColor;
        label.alignment = anchor;
        label.text = text;

        return label;
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        rect.sizeDelta = size;

        var image = go.AddComponent<Image>();
        image.color = ButtonColor;

        var button = go.AddComponent<Button>();
        button.targetGraphic = image;

        var text = CreateText(name + "Label", rect, label, 20, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        return button;
    }

    private static RectTransform CreateRow(RectTransform parent, string name, float minY, float maxY)
    {
        var row = CreateRect(name, parent);
        row.anchorMin = new Vector2(0f, minY);
        row.anchorMax = new Vector2(1f, maxY);
        row.offsetMin = Vector2.zero;
        row.offsetMax = Vector2.zero;
        return row;
    }

    private static void AnchorLeft(RectTransform rect, float padding)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(padding, 0f);
    }

    private static void AnchorRight(RectTransform rect, float padding)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-padding, 0f);
    }

    private static void AnchorCenter(RectTransform rect, float x, float y)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        if (Application.isPlaying)
        {
            Object.DontDestroyOnLoad(go);
        }
    }

    private static Font GetDefaultFont()
    {
        var custom = Resources.Load<Font>("PJXT_DefaultFont");
        return custom != null ? custom : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
