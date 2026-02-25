// MartialSkillDefinition.cs
using System;
using UnityEngine;

[Serializable]
public class MartialSkillDefinition
{
    public string id = "martial_skill";
    public string displayName = "武学";
    [TextArea] public string description;

    [Header("Flat bonuses per level (before 阶段倍率)")]
    public double flatQiBase = 1;
    public double flatGoldBase = 0;
    public double flatPowerBase = 0;
    public double flatGrowth = 1.35;

    [Header("Percentage bonuses per level")]
    public double pctQiBase = 0.001;
    public double pctGoldBase = 0;
    public double pctPowerBase = 0;
    public double pctGrowth = 1.18;

    [Header("Upgrade cost (金币+斗气)")]
    public double goldCostBase = 20;
    public double qiCostBase = 10;
    public double costGrowth = 1.35;

    [Header("Mastery")]
    public int maxLevel = 10;
    [Tooltip("满级后一次性附加的额外收益")]
    public MartialSkillBonus masteryBonus;
}

[Serializable]
public struct MartialSkillBonus
{
    public double qiFlat;
    public double goldFlat;
    public double powerFlat;
    public double qiPct;
    public double goldPct;
    public double powerPct;

    public bool IsZero =>
        Math.Abs(qiFlat) < 1e-9 && Math.Abs(goldFlat) < 1e-9 && Math.Abs(powerFlat) < 1e-9 &&
        Math.Abs(qiPct) < 1e-9 && Math.Abs(goldPct) < 1e-9 && Math.Abs(powerPct) < 1e-9;

    public static MartialSkillBonus operator +(MartialSkillBonus a, MartialSkillBonus b)
    {
        return new MartialSkillBonus
        {
            qiFlat = a.qiFlat + b.qiFlat,
            goldFlat = a.goldFlat + b.goldFlat,
            powerFlat = a.powerFlat + b.powerFlat,
            qiPct = a.qiPct + b.qiPct,
            goldPct = a.goldPct + b.goldPct,
            powerPct = a.powerPct + b.powerPct
        };
    }
}
