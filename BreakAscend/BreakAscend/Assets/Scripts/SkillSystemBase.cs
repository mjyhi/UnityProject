// SkillSystemBase.cs
/// <summary>
/// 功法/斗技/门派/异火/头衔等纵向系统的抽象基类：封装存档、升级、加成和 Modifier 接口。
/// 继承类只需要提供配置数组与解锁判定即可，便于快速扩展新的系统。
/// </summary>
using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class SkillSystemBase : MonoBehaviour, ISkillSystem
{
    [InspectorName("配置")]
    public GameConfig config;
    [InspectorName("解锁管理器")]
    public UnlockManager unlocks;

    protected int[] levels = Array.Empty<int>();
    protected readonly Dictionary<string, int> indexById = new();

    public event Action OnChanged;

    protected virtual void Awake()
    {
        BuildIndex();
    }

    #region Abstract hooks
    protected abstract MartialSkillDefinition[] Definitions { get; }
    protected abstract bool IsUnlocked { get; }
    protected abstract int[] ReadSavedLevels(SaveData data);
    protected abstract void WriteSavedLevels(SaveData data, int[] arr);
    protected abstract void WriteTotalLevel(SaveData data, int totalLevel);
    #endregion

    #region Common lifecycle
    /// <summary>
    /// 初始化技能等级数组，必要时进行兼容迁移，然后推送 OnChanged。
    /// </summary>
    public virtual void LoadFrom(SaveData data)
    {
        BuildIndex();

        var defs = Definitions;
        int count = defs?.Length ?? 0;
        if (count <= 0)
        {
            levels = Array.Empty<int>();
            WriteSavedLevels(data, levels);
            WriteTotalLevel(data, 0);
            OnChanged?.Invoke();
            return;
        }

        var saved = ReadSavedLevels(data);
        if (saved == null || saved.Length != count)
        {
            var arr = new int[count];
            if (saved != null && saved.Length > 0)
            {
                Array.Copy(saved, arr, Math.Min(count, saved.Length));
            }
            saved = arr;
            WriteSavedLevels(data, saved);
        }

        levels = saved;
        for (int i = 0; i < levels.Length; i++)
        {
            int max = GetMaxLevel(i);
            if (levels[i] < 0) levels[i] = 0;
            if (levels[i] > max) levels[i] = max;
        }

        WriteTotalLevel(data, TotalLevel);
        OnChanged?.Invoke();
    }

    public virtual void WriteTo(SaveData data)
    {
        WriteSavedLevels(data, levels);
        WriteTotalLevel(data, TotalLevel);
    }

    private void BuildIndex()
    {
        indexById.Clear();
        var defs = Definitions;
        if (defs == null) return;
        for (int i = 0; i < defs.Length; i++)
        {
            var def = defs[i];
            if (def == null || string.IsNullOrEmpty(def.id)) continue;
            if (!indexById.ContainsKey(def.id))
            {
                indexById.Add(def.id, i);
            }
        }
    }
    #endregion

    #region Metrics
    public int TotalLevel
    {
        get
        {
            if (levels == null) return 0;
            int sum = 0;
            foreach (int lvl in levels) sum += lvl;
            return sum;
        }
    }

    private int GetMaxLevel(int index)
    {
        var defs = Definitions;
        if (defs == null || index < 0 || index >= defs.Length || defs[index] == null) return 10;
        return Math.Max(1, defs[index].maxLevel);
    }
    #endregion

    #region ISkillSystem
    public bool ContainsSkill(string skillId)
    {
        if (string.IsNullOrEmpty(skillId)) return false;
        return indexById.ContainsKey(skillId);
    }

    public MartialSkillInfo GetSkillInfo(string skillId)
    {
        var info = new MartialSkillInfo();
        if (string.IsNullOrEmpty(skillId)) return info;
        var defs = Definitions;
        if (defs == null) return info;
        if (!indexById.TryGetValue(skillId, out int index)) return info;
        var def = defs[index];
        if (def == null) return info;

        int level = (levels != null && index < levels.Length) ? levels[index] : 0;
        info.definition = def;
        info.level = level;
        info.maxLevel = Math.Max(1, def.maxLevel);
        info.totalBonus = CalculateCumulativeBonus(def, level);
        info.nextLevelBonus = level >= def.maxLevel ? default : CalculateLevelBonus(def, level + 1);
        info.nextCost = level >= def.maxLevel ? default : GetUpgradeCost(def, level);

        return info;
    }

    /// <summary>
    /// 执行一次升级：扣除 Wallet 资源、提升等级、广播变化。
    /// </summary>
    public bool TryUpgradeSkill(string skillId, Wallet wallet)
    {
        if (!IsUnlocked) return false;
        if (wallet == null || string.IsNullOrEmpty(skillId)) return false;
        if (!indexById.TryGetValue(skillId, out int index)) return false;

        var defs = Definitions;
        if (defs == null || index >= defs.Length) return false;

        var def = defs[index];
        if (def == null) return false;

        int level = (levels != null && index < levels.Length) ? levels[index] : 0;
        if (level >= def.maxLevel) return false;

        MartialUpgradeCost cost = GetUpgradeCost(def, level);
        if (wallet.Gold < cost.gold || wallet.Qi < cost.qi) return false;

        using (wallet.SuspendNotifications())
        {
            wallet.TrySpend(ResourceType.Gold, cost.gold);
            wallet.TrySpend(ResourceType.Qi, cost.qi);
        }

        levels[index] = level + 1;
        OnChanged?.Invoke();
        return true;
    }
    #endregion

    #region Modifiers
    /// <summary>
    /// 将本系统的累计收益注入 ModifierManager，供 IdleManager 统一应用。
    /// </summary>
    public void ApplyModifiers(ModifierManager mods)
    {
        if (mods == null || !IsUnlocked) return;

        MartialSkillBonus total = GetTotalBonus();
        if (total.qiFlat != 0 || total.qiPct != 0) mods.Add(ResourceType.Qi, total.qiFlat, total.qiPct);
        if (total.goldFlat != 0 || total.goldPct != 0) mods.Add(ResourceType.Gold, total.goldFlat, total.goldPct);
        if (total.powerFlat != 0 || total.powerPct != 0) mods.Add(ResourceType.Power, total.powerFlat, total.powerPct);
    }

    public MartialSkillBonus GetTotalBonus()
    {
        var sum = new MartialSkillBonus();
        var defs = Definitions;
        if (defs == null || levels == null) return sum;

        for (int i = 0; i < defs.Length; i++)
        {
            var def = defs[i];
            if (def == null) continue;
            int level = (i < levels.Length) ? levels[i] : 0;
            if (level <= 0) continue;
            sum += CalculateCumulativeBonus(def, level);
        }
        return sum;
    }

    public void GetPercentBonuses(out double qiPct, out double goldPct, out double powerPct)
    {
        MartialSkillBonus total = GetTotalBonus();
        qiPct = total.qiPct;
        goldPct = total.goldPct;
        powerPct = total.powerPct;
    }

    public void ResetSystem()
    {
        if (levels == null || levels.Length == 0) return;
        bool changed = false;
        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i] > 0)
            {
                levels[i] = 0;
                changed = true;
            }
        }
        if (changed) OnChanged?.Invoke();
    }
    #endregion

    #region Bonus helpers
    private static MartialSkillBonus CalculateCumulativeBonus(MartialSkillDefinition def, int level)
    {
        var total = new MartialSkillBonus();
        if (def == null || level <= 0) return total;

        for (int i = 1; i <= level; i++)
        {
            total += CalculateLevelBonus(def, i);
        }

        if (level >= def.maxLevel && !def.masteryBonus.IsZero)
        {
            total += def.masteryBonus;
        }

        return total;
    }

    private static MartialSkillBonus CalculateLevelBonus(MartialSkillDefinition def, int level)
    {
        var bonus = new MartialSkillBonus();
        if (def == null || level <= 0) return bonus;

        double tier = GetTierMultiplier(level);
        double flatScale = Math.Pow(def.flatGrowth, level - 1);
        double pctScale = Math.Pow(def.pctGrowth, level - 1);

        bonus.qiFlat = def.flatQiBase * tier * flatScale;
        bonus.goldFlat = def.flatGoldBase * tier * flatScale;
        bonus.powerFlat = def.flatPowerBase * tier * flatScale;

        bonus.qiPct = def.pctQiBase * tier * pctScale;
        bonus.goldPct = def.pctGoldBase * tier * pctScale;
        bonus.powerPct = def.pctPowerBase * tier * pctScale;

        return bonus;
    }

    private static MartialUpgradeCost GetUpgradeCost(MartialSkillDefinition def, int currentLevel)
    {
        int nextLevel = currentLevel + 1;
        double tier = GetTierMultiplier(nextLevel);
        double growth = Math.Pow(def.costGrowth, currentLevel);

        return new MartialUpgradeCost
        {
            gold = Math.Max(0, def.goldCostBase * tier * growth),
            qi = Math.Max(0, def.qiCostBase * tier * growth)
        };
    }

    private static readonly double[] TierMultipliers = { 1d, 8d, 80d, 1000d };
    private static double GetTierMultiplier(int level)
    {
        if (level <= 3) return TierMultipliers[0];
        if (level <= 6) return TierMultipliers[1];
        if (level <= 9) return TierMultipliers[2];
        return TierMultipliers[3];
    }
    #endregion
}

public struct MartialSkillInfo
{
    public MartialSkillDefinition definition;
    public int level;
    public int maxLevel;
    public MartialSkillBonus totalBonus;
    public MartialSkillBonus nextLevelBonus;
    public MartialUpgradeCost nextCost;
}

public struct MartialUpgradeCost
{
    public double gold;
    public double qi;
}
