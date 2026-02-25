#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class AutoSceneSetup
{
    private const string ConfigPath = "Assets/Data/GameConfig.asset";

    [MenuItem("PJXT/Setup/Auto Configure Scene")]
    public static void AutoConfigureScene()
    {
        var root = GameObject.Find("GameRoot");
        if (!root)
        {
            root = new GameObject("GameRoot");
            Undo.RegisterCreatedObjectUndo(root, "Create GameRoot");
        }

        var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
        if (!config)
        {
            Debug.LogError($"未找到 GameConfig：{ConfigPath}");
            return;
        }

        var save = GetOrAdd<SaveManager>(root);
        var wallet = GetOrAdd<Wallet>(root);
        var mods = GetOrAdd<ModifierManager>(root);
        var prog = GetOrAdd<ProgressionManager>(root);
        var unlocks = GetOrAdd<UnlockManager>(root);
        var martial = GetOrAdd<MartialSystem>(root);
        var battleArts = GetOrAdd<BattleArtSystem>(root);
        var flame = GetOrAdd<FlameSystem>(root);
        var sect = GetOrAdd<SectSystem>(root);
        var title = GetOrAdd<TitleSystem>(root);
        var inheritance = GetOrAdd<InheritanceSystem>(root);
        var legacy = GetOrAdd<LegacyManager>(root);
        var idle = GetOrAdd<IdleManager>(root);
        var uiHud = GetOrAdd<UIHud>(root);

        idle.config = config;
        idle.save = save;
        idle.wallet = wallet;
        idle.mods = mods;
        idle.prog = prog;
        idle.unlocks = unlocks;
        idle.martial = martial;
        idle.battleArts = battleArts;
        idle.flame = flame;
        idle.sect = sect;
        idle.title = title;
        idle.inheritanceSystem = inheritance;
        idle.legacySystem = legacy;

        prog.config = config;
        martial.config = config;
        martial.unlocks = unlocks;
        battleArts.config = config;
        battleArts.unlocks = unlocks;
        flame.config = config;
        flame.unlocks = unlocks;
        sect.config = config;
        sect.unlocks = unlocks;
        title.config = config;
        title.unlocks = unlocks;
        inheritance.config = config;
        inheritance.unlocks = unlocks;
        unlocks.config = config;

        uiHud.config = config;
        uiHud.idle = idle;
        uiHud.wallet = wallet;
        uiHud.prog = prog;
        uiHud.unlocks = unlocks;
        uiHud.martial = martial;
        uiHud.battleArts = battleArts;
        uiHud.flame = flame;
        uiHud.sect = sect;
        uiHud.title = title;
        uiHud.inheritanceSystem = inheritance;

        var canvas = Object.FindObjectOfType<Canvas>();
        if (!canvas)
        {
            var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas");
        }
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (!scaler) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 2368);

        if (!Object.FindObjectOfType<EventSystem>())
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        CleanupLegacyHud(canvas.transform);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/SourceHanSansSC-Regular SDF.asset");

        var hudRoot = CreateHudRoot(canvas.transform);
        float cursorY = -20f;

        var headerSection = CreateSection(hudRoot, "HudSectionHeader", 90f, ref cursorY);
        var realmText = CreateText(headerSection, "TxtRealm", new Vector2(0, -20), new Vector2(820, 52), "斗气大陆 · 淬体境 · 1层", font, 40);

        var statsSection = CreateSection(hudRoot, "HudSectionStats", 240f, ref cursorY);
        var qiText = CreateText(statsSection, "TxtQi", new Vector2(-300, -30), new Vector2(280, 44), "斗气：0", font, 30, TextAlignmentOptions.Left);
        var goldText = CreateText(statsSection, "TxtGold", new Vector2(0, -30), new Vector2(280, 44), "金钱：0", font, 30, TextAlignmentOptions.Center);
        var powerText = CreateText(statsSection, "TxtPower", new Vector2(300, -30), new Vector2(280, 44), "战斗力：0", font, 30, TextAlignmentOptions.Right);
        var qiPerSecText = CreateText(statsSection, "TxtQiPerSec", new Vector2(-300, -110), new Vector2(280, 34), "吸纳速度：0/秒", font, 26, TextAlignmentOptions.Left);
        var goldPerSecText = CreateText(statsSection, "TxtGoldPerSec", new Vector2(0, -110), new Vector2(280, 34), "金钱增长：0/秒", font, 26, TextAlignmentOptions.Center);
        var powerPerSecText = CreateText(statsSection, "TxtPowerPerSec", new Vector2(300, -110), new Vector2(280, 34), "战斗力增长：0/秒", font, 26, TextAlignmentOptions.Right);
        var breakButton = CreateButton(statsSection, "BreakButton", new Vector2(-300, -170), new Vector2(200, 56), "突破", font);
        var nextCostText = CreateText(statsSection, "TxtNextCost", new Vector2(0, -170), new Vector2(280, 34), "突破消耗：0", font, 26);
        var breakRealmButton = CreateButton(statsSection, "BreakRealmButton", new Vector2(300, -170), new Vector2(200, 56), "破界", font);

        var progressSection = CreateSection(hudRoot, "HudSectionProgress", 130f, ref cursorY);
        var progressValue = CreateText(progressSection, "TxtProgressValue", new Vector2(0, -25), new Vector2(780, 30), "吐纳进度：0.0 / 5.0秒", font, 28);
        var progressFill = CreateProgressBar(progressSection, "ProgressBar", new Vector2(0, -70), new Vector2(780, 40));
        var progressDesc = CreateText(progressSection, "TxtProgressDesc", new Vector2(0, -105), new Vector2(780, 26), "永无止境地吸收天地灵气……", font, 24);

        var featureSection = CreateSection(hudRoot, "HudSectionFeatures", 820f, ref cursorY);
        var featureLayout = featureSection.gameObject.GetComponent<VerticalLayoutGroup>();
        if (!featureLayout)
        {
            featureLayout = featureSection.gameObject.AddComponent<VerticalLayoutGroup>();
        }
        featureLayout.padding = new RectOffset(10, 10, 10, 10);
        featureLayout.spacing = 16f;
        featureLayout.childControlHeight = true;
        featureLayout.childForceExpandHeight = false;
        var featureList = GetOrAdd<FeatureListUI>(featureSection.gameObject);
        featureList.font = font;

        var breakLabel = breakButton.GetComponentInChildren<TextMeshProUGUI>();
        var breakRealmLabel = breakRealmButton.GetComponentInChildren<TextMeshProUGUI>();

        uiHud.txtRealm = realmText;
        uiHud.txtQi = qiText;
        uiHud.txtGold = goldText;
        uiHud.txtPower = powerText;
        uiHud.txtQiPerSec = qiPerSecText;
        uiHud.txtGoldPerSec = goldPerSecText;
        uiHud.txtPowerPerSec = powerPerSecText;
        uiHud.txtNextCost = nextCostText;
        uiHud.txtProgressValue = progressValue;
        uiHud.txtProgressDesc = progressDesc;
        uiHud.txtBreakButton = breakLabel;
        uiHud.txtBreakRealmButton = breakRealmLabel;
        uiHud.featureList = featureList;
        uiHud.progressFill = progressFill;
        uiHud.hudFont = font;

        uiHud.btnBreakthrough = breakButton;
        uiHud.btnBreakRealm = breakRealmButton;

        EditorSceneManager.MarkAllScenesDirty();
        Debug.Log("自动配置完成：GameRoot + HUD 已重新生成，使用思源黑体显示。");
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var comp = go.GetComponent<T>();
        if (!comp)
        {
            comp = Undo.AddComponent<T>(go);
        }
        return comp;
    }

    private static void CleanupLegacyHud(Transform canvasTransform)
    {
        string[] legacy =
        {
            "TxtRealm", "TxtRealmTime",
            "TxtQi", "TxtGold", "TxtPower", "TxtNextCost",
            "TxtMartial", "TxtSect",
            "BreakthroughButton", "BreakButton", "BreakRealmButton",
            "MartialUpgradeButton", "SectUpgradeButton",
            "TxtQiPerSec", "TxtGoldPerSec", "TxtPowerPerSec", "TxtBonusSummary",
            "HudSectionActions", "HudSectionTabs", "HudSectionBonus"
        };

        foreach (var name in legacy)
        {
            var child = canvasTransform.Find(name);
            if (child) Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    private static RectTransform CreateHudRoot(Transform parent)
    {
        var rect = GetOrCreateRectTransform(parent, "HUDRoot");
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -80f);
        rect.sizeDelta = new Vector2(960f, 2000f);
        return rect;
    }

    private static RectTransform CreateSection(RectTransform parent, string name, float height, ref float cursorY, bool withBackground = true)
    {
        var rect = GetOrCreateRectTransform(parent, name);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, cursorY);
        rect.sizeDelta = new Vector2(900f, height);
        cursorY -= height + 12f;

        var image = rect.GetComponent<Image>();
        var outline = rect.GetComponent<Outline>();
        if (withBackground)
        {
            if (!image) image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.38f);
            if (!outline) outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.2f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
        else
        {
            if (image) Object.DestroyImmediate(image);
            if (outline) Object.DestroyImmediate(outline);
        }

        return rect;
    }

    private static Image CreateProgressBar(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
    {
        var rect = GetOrCreateRectTransform(parent, name);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        var bg = rect.GetComponent<Image>();
        if (!bg) bg = rect.gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        var outline = rect.GetComponent<Outline>();
        if (!outline) outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.2f);
        outline.effectDistance = new Vector2(2f, -2f);

        var fillRect = GetOrCreateRectTransform(rect, "Fill");
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(10f, 10f);
        fillRect.offsetMax = new Vector2(-10f, -10f);
        var fill = fillRect.GetComponent<Image>();
        if (!fill) fill = fillRect.gameObject.AddComponent<Image>();
        fill.color = new Color(0.45f, 0.78f, 1f, 0.8f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0.25f;

        return fill;
    }

    private static RectTransform GetOrCreateRectTransform(Transform parent, string name)
    {
        var existing = parent.Find(name);
        RectTransform rect;
        if (existing)
        {
            rect = existing.GetComponent<RectTransform>();
            if (!rect) rect = existing.gameObject.AddComponent<RectTransform>();
            if (existing.parent != parent)
            {
                existing.SetParent(parent, false);
            }
        }
        else
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            rect = go.GetComponent<RectTransform>();
        }

        return rect;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string defaultText, TMP_FontAsset font, int fontSize = 32, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool enableWordWrap = false)
    {
        var existing = parent.Find(name);
        GameObject go;
        if (existing)
        {
            go = existing.gameObject;
            if (go.transform.parent != parent)
            {
                go.transform.SetParent(parent, false);
            }
        }
        else
        {
            go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        }

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (!tmp) tmp = Undo.AddComponent<TextMeshProUGUI>(go);
        tmp.alignment = alignment;
        tmp.fontSize = fontSize;
        tmp.enableWordWrapping = enableWordWrap;
        if (font) tmp.font = font;
        if (string.IsNullOrEmpty(tmp.text) || tmp.text.StartsWith("New Text"))
            tmp.text = defaultText;

        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string label, TMP_FontAsset font)
    {
        var existing = parent.Find(name);
        GameObject go;
        if (existing)
        {
            go = existing.gameObject;
            if (go.transform.parent != parent)
            {
                go.transform.SetParent(parent, false);
            }
        }
        else
        {
            go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        }

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var image = go.GetComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.2f);

        var tmp = go.GetComponentInChildren<TextMeshProUGUI>();
        if (!tmp)
        {
            var textGO = new GameObject("Label", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var rectText = textGO.GetComponent<RectTransform>();
            rectText.anchorMin = Vector2.zero;
            rectText.anchorMax = Vector2.one;
            rectText.offsetMin = rectText.offsetMax = Vector2.zero;
            tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 30;
        }
        tmp.text = label;
        if (font) tmp.font = font;

        return go.GetComponent<Button>();
    }
}
#endif
