// GameConfig.cs
/// <summary>
/// 全局策划配置：定义各界面曲线、技能列表、解锁条件等。ScriptableObject 形式方便调参。
/// RealmDefinition 及其 Feature 数据用于 FeatureListUI 生成 UI。
/// </summary>
using System;
using UnityEngine;

[CreateAssetMenu(menuName = "PJXT/Game Config", fileName = "GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("Offline")]
    public float offlineCapSeconds = 8f * 3600f;

    [Header("Realm definitions")]
    [Tooltip("界面（斗气大陆、人界等）的平衡配置。若为空，则使用内置斗气大陆默认值。")]
    public RealmDefinition[] realms;

    [Header("Martial (武学)")]
    public float martialPowerPctPerLevel = 0.003f;   // 旧参数：破界折算时仍沿用
    public float martialQiPctPerLevel = 0.001f;
    public float martialGoldPctPerLevel = 0.001f;
    [Tooltip("10本功法的完整定义")]
    public MartialSkillDefinition[] martialSkills = Array.Empty<MartialSkillDefinition>();

    [Header("Battle Arts (斗技)")]
    [Tooltip("斗技系统的完整定义")]
    public MartialSkillDefinition[] battleArtSkills = Array.Empty<MartialSkillDefinition>();
    public int unlockBattleArtAtStageIndex = 0;
    public int unlockBattleArtAtSubLevel = 4;

    [Header("Flame (异火)")]
    [Tooltip("异火系统的完整定义")]
    public MartialSkillDefinition[] flameSkills = Array.Empty<MartialSkillDefinition>();
    public int unlockFlameAtStageIndex = 2; // 斗师
    public int unlockFlameAtSubLevel = 1;

    [Header("Unlock rules (MVP)")]
    public int unlockMartialAtStageIndex = 0; // 淬体境
    public int unlockMartialAtSubLevel = 2;   // 2层解锁

    [Header("Legacy conversion")]
    [Tooltip("破界时，将各系统产生的当前界面增益折算为永久加成的倍率（例如0.3=30%带入下一界面）")]
    [Range(0f, 1f)]
    public float legacyConversionRatio = 0.3f;

    [Header("Sect (门派)")]
    public float sectQiPctPerLevel = 0.02f;
    public float sectUpgradeGoldBase = 100f;
    public float sectUpgradeGoldGrowth = 1.3f;
    public int unlockSectAtStageIndex = 4;   // 斗灵
    public int unlockSectAtSubLevel = 1;
    [Tooltip("门派技能定义；为空则根据旧配置自动生成一个占位技能")]
    public MartialSkillDefinition[] sectSkills = Array.Empty<MartialSkillDefinition>();

    [Header("Title (头衔)")]
    [Tooltip("头衔系统的完整定义")]
    public MartialSkillDefinition[] titleSkills = Array.Empty<MartialSkillDefinition>();
    public int unlockTitleAtStageIndex = 7; // 斗尊
    public int unlockTitleAtSubLevel = 1;

    [Header("Inheritance (传承)")]
    [Tooltip("传承系统的完整定义")]
    public MartialSkillDefinition[] inheritanceSkills = Array.Empty<MartialSkillDefinition>();
    public int unlockInheritanceAtStageIndex = 0; // 斗者
    public int unlockInheritanceAtSubLevel = 3;

    private static RealmDefinition _fallbackRealm;

    public RealmDefinition GetRealm(int realmIndex)
    {
        if (realms != null && realmIndex >= 0 && realmIndex < realms.Length)
        {
            var realm = realms[realmIndex];
            if (realm != null) return realm;
        }

        if (_fallbackRealm == null)
        {
            _fallbackRealm = RealmDefinition.CreateDefaultDouqi();
        }
        return _fallbackRealm;
    }
}

[Serializable]
public class RealmDefinition
{
    public const int SublevelsPerStage = 10;

    [Header("Basic info")]
    public string id = "douqi";
    public string displayName = "斗气大陆";
    public string energyDisplayName = "斗气";

    [Header("Stage naming (10 total)")]
    public string[] stageNames = new[]
    {
        "斗气", "斗者", "斗师", "斗灵", "斗王",
        "斗皇", "斗宗", "斗尊", "斗圣", "斗帝"
    };

    [Header("Per-second production")]
    public float baseEnergyPerSec = 1f;
    public float baseGoldPerSec = 0.2f;
    public float basePowerPerSec = 0.6f;
    [Tooltip("每升1个小境界的挂机产出乘数")]
    public float perSecGrowth = 1.08f;

    [Header("Breakthrough formula")]
    public float baseCost = 15f;
    public float levelGrowth = 1.125f;
    public float stageBreakMultiplier = 3.5f;
    [Tooltip("各大境界的额外倍数（长度10）")]
    public float[] stageTierMultipliers = new[]
    {
        1.0f, 1.6f, 2.4f, 3.6f, 5.4f, 8.0f, 11.5f, 16.5f, 23.5f, 33.0f
    };
    [Tooltip("同一大境界内每提升1层附加的倍率斜率，例如0.02=层数*2%")]
    public float subLevelPenaltySlope = 0.02f;
    [Tooltip("末期额外倍率（长度10，不需要时填1）")]
    public float[] lateStageMultipliers = new[]
    {
        1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.3f, 1.6f, 1.6f
    };

    [Header("Realm Features")]
    public RealmFeatureDefinition[] featureDefinitions = Array.Empty<RealmFeatureDefinition>();

    public string GetStageName(int stageIndex)
    {
        if (stageNames != null && stageIndex >= 0 && stageIndex < stageNames.Length)
            return stageNames[stageIndex];
        return $"阶段{stageIndex + 1}";
    }

    public float GetStageTier(int stageIndex)
    {
        if (stageTierMultipliers != null && stageIndex >= 0 && stageIndex < stageTierMultipliers.Length)
            return Mathf.Max(0.01f, stageTierMultipliers[stageIndex]);
        return 1f;
    }

    public float GetLateStageMultiplier(int stageIndex)
    {
        if (lateStageMultipliers != null && stageIndex >= 0 && stageIndex < lateStageMultipliers.Length)
            return Mathf.Max(1f, lateStageMultipliers[stageIndex]);
        return 1f;
    }

    public static RealmDefinition CreateDefaultDouqi()
    {
        return new RealmDefinition
        {
            featureDefinitions = new[]
            {
                new RealmFeatureDefinition
                {
                    id = "martial",
                    displayName = "武学",
                    unlockStageIndex = 0,
                    unlockSubLevel = 2,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "八极崩", effect = "+斗气吸纳速度", costHint = "消耗：金币/斗气" },
                        new RealmFeatureEntryDefinition { name = "六合游身尺", effect = "+战斗力增长", costHint = "消耗：金币" }
                    }
                },
                new RealmFeatureDefinition
                {
                    id = "battleArt",
                    displayName = "斗技",
                    unlockStageIndex = 0,
                    unlockSubLevel = 4,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "炎莲掌", effect = "+战斗力", costHint = "消耗：斗气" }
                    }
                },
                new RealmFeatureDefinition
                {
                    id = "flame",
                    displayName = "异火",
                    unlockStageIndex = 2, // 斗师
                    unlockSubLevel = 1,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "青莲地心火", effect = "+斗气与战斗力", costHint = "消耗：斗气/稀有材料" }
                    }
                },
                new RealmFeatureDefinition
                {
                    id = "sect",
                    displayName = "门派",
                    unlockStageIndex = 4, // 斗王
                    unlockSubLevel = 1,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "门派令", effect = "+全部资源%", costHint = "消耗：金币", skillId = "sect_core" }
                    }
                },
                new RealmFeatureDefinition
                {
                    id = "title",
                    displayName = "头衔",
                    unlockStageIndex = 7, // 斗尊
                    unlockSubLevel = 1,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "斗尊封号", effect = "斗尊勋章，提升战斗力。", costHint = "消耗：金币/斗气", skillId = "title_dzfh", unlockStageIndex = 7, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "圣军统领", effect = "统领圣军，金增战增同步提升。", costHint = "消耗：金币/斗气", skillId = "title_sjtl", unlockStageIndex = 7, unlockSubLevel = 5 },
                        new RealmFeatureEntryDefinition { name = "天穹镇守", effect = "镇守天穹，巩固吸纳与战力。", costHint = "消耗：金币/斗气", skillId = "title_tqzs", unlockStageIndex = 8, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "星河战侯", effect = "星河战侯令，兼顾财富与战力。", costHint = "消耗：金币/斗气", skillId = "title_xhzh", unlockStageIndex = 8, unlockSubLevel = 4 },
                        new RealmFeatureEntryDefinition { name = "炎盟霸侯", effect = "炎盟霸侯勋章，全面增幅。", costHint = "消耗：金币/斗气", skillId = "title_ymbh", unlockStageIndex = 8, unlockSubLevel = 8 },
                        new RealmFeatureEntryDefinition { name = "无极战相", effect = "无极战相，稳定输出战斗力。", costHint = "消耗：金币/斗气", skillId = "title_wjzx", unlockStageIndex = 9, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "苍穹圣使", effect = "圣使赐福，加速战斗与修炼。", costHint = "消耗：金币/斗气", skillId = "title_cqss", unlockStageIndex = 9, unlockSubLevel = 3 },
                        new RealmFeatureEntryDefinition { name = "帝典玄侯", effect = "帝典玄侯，拓展战斗潜能。", costHint = "消耗：金币/斗气", skillId = "title_ddxh", unlockStageIndex = 9, unlockSubLevel = 5 },
                        new RealmFeatureEntryDefinition { name = "九天圣王", effect = "圣王之尊，战斗爆发倍增。", costHint = "消耗：金币/斗气", skillId = "title_jtsw", unlockStageIndex = 9, unlockSubLevel = 8 },
                        new RealmFeatureEntryDefinition { name = "玄渊道君", effect = "玄渊道君，终极头衔加成。", costHint = "消耗：金币/斗气", skillId = "title_xydj", unlockStageIndex = 9, unlockSubLevel = 10 }
                    }
                },
                new RealmFeatureDefinition
                {
                    id = "inheritance",
                    displayName = "传承",
                    unlockStageIndex = 1, // 斗者
                    unlockSubLevel = 3,
                    entries = new[]
                    {
                        new RealmFeatureEntryDefinition { name = "青黎家学", effect = "家族基础传承：稳固根基，提升吸纳下限。", costHint = "升级消耗金币与斗气", skillId = "inherit_qingli", unlockStageIndex = 1, unlockSubLevel = 3 },
                        new RealmFeatureEntryDefinition { name = "焚阳支脉", effect = "炎属性血脉觉醒：高热炼体、战力精进。", costHint = "升级消耗金币与斗气", skillId = "inherit_fanyang", unlockStageIndex = 2, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "天凤血裔", effect = "天凤羽灵护体：灼焰净化，兼顾财富。", costHint = "升级消耗金币与斗气", skillId = "inherit_tianfeng", unlockStageIndex = 3, unlockSubLevel = 5 },
                        new RealmFeatureEntryDefinition { name = "真龙骨脉", effect = "真龙骨脉锻身：战力爆发并减轻突破压力。", costHint = "升级消耗金币与斗气", skillId = "inherit_zhenlong", unlockStageIndex = 4, unlockSubLevel = 3 },
                        new RealmFeatureEntryDefinition { name = "远古玄皇血", effect = "玄皇血缘回归：储能效率与离线上限提升。", costHint = "升级消耗金币与斗气", skillId = "inherit_xuanhuang", unlockStageIndex = 6, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "流云散修札", effect = "散修笔札：炼气与突破心得兼收并蓄。", costHint = "升级消耗金币与斗气", skillId = "inherit_liuyun", unlockStageIndex = 1, unlockSubLevel = 5 },
                        new RealmFeatureEntryDefinition { name = "天罡剑阙秘卷", effect = "剑阙古宗衣钵：斗技威力与升级效率并增。", costHint = "升级消耗金币与斗气", skillId = "inherit_tiangang", unlockStageIndex = 3, unlockSubLevel = 2 },
                        new RealmFeatureEntryDefinition { name = "九星塔残页", effect = "陨落强者残页：炼化星辰之力，提升财富与储能暴击。", costHint = "升级消耗金币与斗气", skillId = "inherit_jiuxing", unlockStageIndex = 5, unlockSubLevel = 4 },
                        new RealmFeatureEntryDefinition { name = "苍穹斗圣烙印", effect = "斗圣烙印：破界转化倍率显著提升。", costHint = "升级消耗金币与斗气", skillId = "inherit_cangqiong", unlockStageIndex = 7, unlockSubLevel = 1 },
                        new RealmFeatureEntryDefinition { name = "万域帝魂传承", effect = "帝魂赐福：全系乘算加成并开启终极特效。", costHint = "升级消耗金币与斗气", skillId = "inherit_manyu", unlockStageIndex = 9, unlockSubLevel = 3 }
                    }
                }
            }
        };
    }
}

[Serializable]
public class RealmFeatureEntryDefinition
{
    public string name;
    [TextArea] public string effect;
    public string costHint;
    [Tooltip("若写入功法ID，则该条目会展示针对性的升级信息")]
    public string skillId;
    [Tooltip("单条目额外的解锁条件，-1 表示继承面板的解锁阶段")]
    public int unlockStageIndex = -1;
    public int unlockSubLevel = 1;
}

[Serializable]
public class RealmFeatureDefinition
{
    public string id;
    public string displayName;
    public int unlockStageIndex;
    public int unlockSubLevel = 1;
    public RealmFeatureEntryDefinition[] entries = Array.Empty<RealmFeatureEntryDefinition>();
}
