#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UIHud))]
public class UIHudEditor : Editor
{
    private SerializedProperty config;
    private SerializedProperty idle;
    private SerializedProperty wallet;
    private SerializedProperty prog;
    private SerializedProperty unlocks;
    private SerializedProperty martial;
    private SerializedProperty battleArts;
    private SerializedProperty flame;
    private SerializedProperty sect;
    private SerializedProperty title;
    private SerializedProperty inheritanceSystem;

    private SerializedProperty txtRealm;
    private SerializedProperty txtQi;
    private SerializedProperty txtGold;
    private SerializedProperty txtPower;
    private SerializedProperty txtQiPerSec;
    private SerializedProperty txtGoldPerSec;
    private SerializedProperty txtPowerPerSec;
    private SerializedProperty txtNextCost;
    private SerializedProperty txtProgressValue;
    private SerializedProperty txtProgressDesc;
    private SerializedProperty txtBreakButton;
    private SerializedProperty txtBreakRealmButton;
    private SerializedProperty txtBreakRealmHint;
    private SerializedProperty featureList;

    private SerializedProperty hudFont;
    private SerializedProperty progressFill;
    private SerializedProperty theme;
    private SerializedProperty breathingCycleSeconds;

    private SerializedProperty btnBreakthrough;
    private SerializedProperty btnBreakRealm;
    private SerializedProperty btnBreathCollect;
    private SerializedProperty progressClickArea;
    private SerializedProperty extraFeatureSkillSystems;
    private SerializedProperty realmLockedHint;

    private void OnEnable()
    {
        config = serializedObject.FindProperty("config");
        idle = serializedObject.FindProperty("idle");
        wallet = serializedObject.FindProperty("wallet");
        prog = serializedObject.FindProperty("prog");
        unlocks = serializedObject.FindProperty("unlocks");
        martial = serializedObject.FindProperty("martial");
        battleArts = serializedObject.FindProperty("battleArts");
        flame = serializedObject.FindProperty("flame");
        sect = serializedObject.FindProperty("sect");
        title = serializedObject.FindProperty("title");
        inheritanceSystem = serializedObject.FindProperty("inheritanceSystem");

        txtRealm = serializedObject.FindProperty("txtRealm");
        txtQi = serializedObject.FindProperty("txtQi");
        txtGold = serializedObject.FindProperty("txtGold");
        txtPower = serializedObject.FindProperty("txtPower");
        txtQiPerSec = serializedObject.FindProperty("txtQiPerSec");
        txtGoldPerSec = serializedObject.FindProperty("txtGoldPerSec");
        txtPowerPerSec = serializedObject.FindProperty("txtPowerPerSec");
        txtNextCost = serializedObject.FindProperty("txtNextCost");
        txtProgressValue = serializedObject.FindProperty("txtProgressValue");
        txtProgressDesc = serializedObject.FindProperty("txtProgressDesc");
        txtBreakButton = serializedObject.FindProperty("txtBreakButton");
        txtBreakRealmButton = serializedObject.FindProperty("txtBreakRealmButton");
        txtBreakRealmHint = serializedObject.FindProperty("txtBreakRealmHint");
        featureList = serializedObject.FindProperty("featureList");

        hudFont = serializedObject.FindProperty("hudFont");
        progressFill = serializedObject.FindProperty("progressFill");
        theme = serializedObject.FindProperty("theme");
        breathingCycleSeconds = serializedObject.FindProperty("breathingCycleSeconds");

        btnBreakthrough = serializedObject.FindProperty("btnBreakthrough");
        btnBreakRealm = serializedObject.FindProperty("btnBreakRealm");
        btnBreathCollect = serializedObject.FindProperty("btnBreathCollect");
        progressClickArea = serializedObject.FindProperty("progressClickArea");
        extraFeatureSkillSystems = serializedObject.FindProperty("extraFeatureSkillSystems");
        realmLockedHint = serializedObject.FindProperty("realmLockedHint");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawSection("核心引用", () =>
        {
            DrawProp(config, "配置");
            DrawProp(idle, "挂机管理器");
            DrawProp(wallet, "钱袋");
            DrawProp(prog, "突破曲线");
            DrawProp(unlocks, "解锁管理器");
            DrawProp(martial, "武学系统");
            DrawProp(battleArts, "斗技系统");
            DrawProp(flame, "异火系统");
            DrawProp(sect, "门派系统");
            DrawProp(title, "头衔系统");
            DrawProp(inheritanceSystem, "传承系统");
        });

        DrawSection("界面文本", () =>
        {
            DrawProp(txtRealm, "境界标题");
            DrawProp(txtQi, "斗气文本");
            DrawProp(txtGold, "金钱文本");
            DrawProp(txtPower, "战斗力文本");
            DrawProp(txtQiPerSec, "吸纳/秒");
            DrawProp(txtGoldPerSec, "金增/秒");
            DrawProp(txtPowerPerSec, "战增/秒");
            DrawProp(txtNextCost, "突破消耗提示");
            DrawProp(txtProgressValue, "吐纳进度值");
            DrawProp(txtProgressDesc, "吐纳/闭关描述");
            DrawProp(txtBreakButton, "突破按钮文字");
            DrawProp(txtBreakRealmButton, "破界按钮文字");
            DrawProp(txtBreakRealmHint, "破界提示文本");
            DrawProp(featureList, "纵向系统列表");
        });

        DrawSection("视觉与主题", () =>
        {
            DrawProp(hudFont, "HUD 字体");
            DrawProp(progressFill, "吐纳条填充");
            DrawProp(theme, "主题资源");
        });

        DrawSection("吐纳周期", () =>
        {
            DrawProp(breathingCycleSeconds, "周天秒数");
        });

        DrawSection("按钮与交互", () =>
        {
            DrawProp(btnBreakthrough, "突破按钮");
            DrawProp(btnBreakRealm, "破界按钮");
            DrawProp(btnBreathCollect, "吐纳点击按钮");
            DrawProp(progressClickArea, "吐纳点击区域");
        });

        DrawSection("扩展系统", () =>
        {
            DrawProp(extraFeatureSkillSystems, "额外系统脚本");
        });

        DrawSection("文案配置", () =>
        {
            DrawProp(realmLockedHint, "破界受限提示");
        });

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawSection(string title, Action content)
    {
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");
        content?.Invoke();
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space();
    }

    private void DrawProp(SerializedProperty prop, string label)
    {
        EditorGUILayout.PropertyField(prop, new GUIContent(label));
    }
}

[CustomEditor(typeof(IdleManager))]
public class IdleManagerEditor : Editor
{
    private SerializedProperty config;
    private SerializedProperty save;
    private SerializedProperty wallet;
    private SerializedProperty mods;
    private SerializedProperty prog;
    private SerializedProperty unlocks;
    private SerializedProperty martial;
    private SerializedProperty battleArts;
    private SerializedProperty flame;
    private SerializedProperty sect;
    private SerializedProperty title;
    private SerializedProperty inheritanceSystem;
    private SerializedProperty legacySystem;

    private void OnEnable()
    {
        config = serializedObject.FindProperty("config");
        save = serializedObject.FindProperty("save");
        wallet = serializedObject.FindProperty("wallet");
        mods = serializedObject.FindProperty("mods");
        prog = serializedObject.FindProperty("prog");
        unlocks = serializedObject.FindProperty("unlocks");
        martial = serializedObject.FindProperty("martial");
        battleArts = serializedObject.FindProperty("battleArts");
        flame = serializedObject.FindProperty("flame");
        sect = serializedObject.FindProperty("sect");
        title = serializedObject.FindProperty("title");
        inheritanceSystem = serializedObject.FindProperty("inheritanceSystem");
        legacySystem = serializedObject.FindProperty("legacySystem");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("核心引用", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");
        DrawProp(config, "配置");
        DrawProp(save, "存档管理器");
        DrawProp(wallet, "钱袋");
        DrawProp(mods, "加成管理器");
        DrawProp(prog, "突破曲线");
        DrawProp(unlocks, "解锁管理器");
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("纵向系统", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");
        DrawProp(martial, "武学系统");
        DrawProp(battleArts, "斗技系统");
        DrawProp(flame, "异火系统");
        DrawProp(sect, "门派系统");
        DrawProp(title, "头衔系统");
        DrawProp(inheritanceSystem, "传承系统");
        DrawProp(legacySystem, "破界感悟");
        EditorGUILayout.EndVertical();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawProp(SerializedProperty prop, string label)
    {
        EditorGUILayout.PropertyField(prop, new GUIContent(label));
    }
}

[CustomEditor(typeof(ProgressionManager))]
public class ProgressionManagerEditor : Editor
{
    private SerializedProperty configProp;
    private bool debugInitialized;
    private int debugRealm;
    private int debugStage;
    private int debugSub;

    private void OnEnable()
    {
        configProp = serializedObject.FindProperty("config");
        debugInitialized = false;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(configProp, new GUIContent("配置"));
        serializedObject.ApplyModifiedProperties();

        var manager = (ProgressionManager)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("当前状态", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("界面索引", manager.RealmIndex.ToString());
        EditorGUILayout.LabelField("境界阶段", manager.StageIndex.ToString());
        EditorGUILayout.LabelField("小层数", manager.SubLevel.ToString());
        EditorGUILayout.LabelField("可破界", manager.CanBreakRealm ? "是" : "否");
        EditorGUILayout.LabelField("有下一界面", manager.HasNextRealm ? "是" : "否");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("快速跳转（仅 Play 模式）", EditorStyles.boldLabel);
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("进入 Play Mode 后才能实时调整境界。", MessageType.Info);
        }

        GUI.enabled = Application.isPlaying;
        if (!debugInitialized || !Application.isPlaying)
        {
            debugRealm = manager.RealmIndex;
            debugStage = manager.StageIndex;
            debugSub = manager.SubLevel;
            debugInitialized = true;
        }

        debugRealm = EditorGUILayout.IntField("目标界面", debugRealm);
        debugStage = EditorGUILayout.IntField("目标阶段", debugStage);
        debugSub = EditorGUILayout.IntField("目标小层", debugSub);

        if (GUILayout.Button("应用跳转") && Application.isPlaying)
        {
            manager.DebugSetProgress(debugRealm, debugStage, debugSub);
            debugRealm = manager.RealmIndex;
            debugStage = manager.StageIndex;
            debugSub = manager.SubLevel;
        }
        GUI.enabled = true;
    }
}
#endif
