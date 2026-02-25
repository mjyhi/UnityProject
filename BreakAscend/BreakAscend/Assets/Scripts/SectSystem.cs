// SectSystem.cs
/// <summary>
/// 门派系统：继承 SkillSystemBase，默认读取 GameConfig.sectSkills，
/// 若缺配置则根据旧门派参数构建一个“门派修炼”占位功法，保证旧档兼容。
/// </summary>
using System;
using UnityEngine;

public class SectSystem : SkillSystemBase
{
    private MartialSkillDefinition[] fallbackDefinitions;

    protected override MartialSkillDefinition[] Definitions
    {
        get
        {
            if (config && config.sectSkills != null && config.sectSkills.Length > 0)
                return config.sectSkills;
            return fallbackDefinitions ??= CreateFallbackDefinitions();
        }
    }

    protected override bool IsUnlocked => unlocks == null || unlocks.SectUnlocked;

    protected override int[] ReadSavedLevels(SaveData data)
    {
        var defs = Definitions;
        int count = defs?.Length ?? 0;
        if (count <= 0) return Array.Empty<int>();

        var saved = data.sectSkillLevels;
        if (saved == null || saved.Length != count)
        {
            var arr = new int[count];
            if (saved != null && saved.Length > 0)
            {
                Array.Copy(saved, arr, Math.Min(count, saved.Length));
            }
            else if (data.sectLevel > 0)
            {
                arr[0] = data.sectLevel;
            }
            saved = arr;
            data.sectSkillLevels = saved;
        }
        return saved;
    }

    protected override void WriteSavedLevels(SaveData data, int[] arr)
    {
        data.sectSkillLevels = arr;
        data.sectLevel = SumLevels(arr);
    }

    protected override void WriteTotalLevel(SaveData data, int totalLevel)
    {
        data.sectLevel = totalLevel;
    }

    public int Level => TotalLevel;

    private MartialSkillDefinition[] CreateFallbackDefinitions()
    {
        double pct = config ? config.sectQiPctPerLevel : 0.02;
        double goldBase = config ? config.sectUpgradeGoldBase : 100d;
        double goldGrowth = config ? config.sectUpgradeGoldGrowth : 1.3d;

        var def = new MartialSkillDefinition
        {
            id = "sect_core",
            displayName = "门派修炼",
            description = "门派传承稳固气海，提供额外吸纳加成。",
            maxLevel = 999,
            pctQiBase = pct,
            pctGoldBase = 0,
            pctPowerBase = 0,
            pctGrowth = 1d,
            flatQiBase = 0,
            flatGoldBase = 0,
            flatPowerBase = 0,
            flatGrowth = 1d,
            goldCostBase = goldBase,
            qiCostBase = 0,
            costGrowth = goldGrowth,
            masteryBonus = default
        };
        return new[] { def };
    }

    private static int SumLevels(int[] arr)
    {
        if (arr == null) return 0;
        int sum = 0;
        foreach (var v in arr) sum += Math.Max(0, v);
        return sum;
    }
}
