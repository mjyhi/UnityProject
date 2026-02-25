using System;
using UnityEngine;

public sealed class GongfaSystem : MonoBehaviour
{
    public const int MaxLevel = 10;
    private const float LevelCostFactor = 0.35f;
    private const float MinEffectiveBonusPercent = 8f;
    private const float SublevelPenaltyPercent = 1f;

    private static readonly float[] StagePenaltyByGap =
    {
        0f,   // 0 个大境界差
        10f,  // +1
        15f,  // +2
        20f,  // +3
        30f,  // +4
        45f,  // +5
        60f,  // +6
        80f,  // +7
        100f, // +8
        120f, // +9
    };

    private readonly int[] _levels = new int[GongfaCatalog.Count];

    public void SetFromData(GongfaData data)
    {
        Array.Clear(_levels, 0, _levels.Length);
        if (data == null || data.levels == null)
        {
            return;
        }

        var count = Mathf.Min(_levels.Length, data.levels.Length);
        for (var i = 0; i < count; i++)
        {
            _levels[i] = Mathf.Clamp(data.levels[i], 0, MaxLevel);
        }
    }

    public GongfaData ToData()
    {
        var copy = new int[_levels.Length];
        Array.Copy(_levels, copy, _levels.Length);
        return new GongfaData
        {
            levels = copy,
        };
    }

    public int GetLevel(int index)
    {
        if (index < 0 || index >= _levels.Length)
        {
            return 0;
        }

        return _levels[index];
    }

    public int GetActiveIndex(ProgressionManager progression)
    {
        if (progression == null)
        {
            return -1;
        }

        var bestIndex = -1;
        var bestStage = -1;
        var bestLevel = -1;
        for (var i = 0; i < _levels.Length; i++)
        {
            var level = _levels[i];
            if (level <= 0)
            {
                continue;
            }

            if (!IsUnlocked(i, progression))
            {
                continue;
            }

            var stage = GongfaCatalog.Get(i).UnlockStage;
            if (stage > bestStage || (stage == bestStage && level > bestLevel))
            {
                bestIndex = i;
                bestStage = stage;
                bestLevel = level;
            }
        }

        return bestIndex;
    }

    public bool IsUnlocked(int index, ProgressionManager progression)
    {
        if (progression == null || index < 0 || index >= _levels.Length)
        {
            return false;
        }

        var stage = progression.StageIndex;
        return stage >= GongfaCatalog.Get(index).UnlockStage;
    }

    public GongfaCost GetUpgradeCost(int index)
    {
        if (index < 0 || index >= _levels.Length)
        {
            return GongfaCost.Empty;
        }

        var def = GongfaCatalog.Get(index);
        return CalculateCost(def, _levels[index]);
    }

    public float GetEffectiveBonusPercent(int index, ProgressionManager progression)
    {
        if (index < 0 || index >= _levels.Length)
        {
            return 0f;
        }

        var level = GetLevel(index);
        if (level <= 0)
        {
            return 0f;
        }

        var def = GongfaCatalog.Get(index);
        var baseBonus = def.GetBonusPercent(level);
        if (baseBonus <= 0f)
        {
            return 0f;
        }

        var efficiency = 100f;
        if (progression != null)
        {
            var gap = progression.StageIndex - def.UnlockStage;
            if (gap > 0)
            {
                var penalty = GetStagePenalty(gap);
                var sublevelPenalty = Mathf.Max(0, Mathf.Clamp(progression.Sublevel, 1, MaxLevel) - 1) * SublevelPenaltyPercent;
                efficiency = 100f - penalty - sublevelPenalty;
            }
        }

        var effective = baseBonus * (efficiency / 100f);
        if (effective < MinEffectiveBonusPercent)
        {
            effective = MinEffectiveBonusPercent;
        }

        return effective;
    }

    public float GetActiveQiBonusPercent(ProgressionManager progression)
    {
        var index = GetActiveIndex(progression);
        if (index < 0)
        {
            return 0f;
        }

        var def = GongfaCatalog.Get(index);
        if (!IsQiEffect(def))
        {
            return 0f;
        }

        return GetEffectiveBonusPercent(index, progression);
    }

    public float GetActiveStoneBonusPercent(ProgressionManager progression)
    {
        var index = GetActiveIndex(progression);
        if (index < 0)
        {
            return 0f;
        }

        var def = GongfaCatalog.Get(index);
        if (!IsStoneEffect(def))
        {
            return 0f;
        }

        return GetEffectiveBonusPercent(index, progression);
    }

    public bool CanUpgrade(int index, Wallet wallet, ProgressionManager progression)
    {
        if (wallet == null || !IsUnlocked(index, progression))
        {
            return false;
        }

        if (GetLevel(index) >= MaxLevel)
        {
            return false;
        }

        var cost = GetUpgradeCost(index);
        return wallet.Qi >= cost.qi && wallet.Stone >= cost.stone;
    }

    public bool TryUpgrade(int index, Wallet wallet, ProgressionManager progression)
    {
        if (!CanUpgrade(index, wallet, progression))
        {
            return false;
        }

        var cost = GetUpgradeCost(index);
        if (!wallet.SpendQi(cost.qi))
        {
            return false;
        }

        if (!wallet.SpendStone(cost.stone))
        {
            wallet.AddQi(cost.qi);
            return false;
        }

        _levels[index] = Mathf.Clamp(_levels[index] + 1, 0, MaxLevel);
        return true;
    }

    private static float GetStagePenalty(int gap)
    {
        if (gap <= 0)
        {
            return 0f;
        }

        var index = Mathf.Clamp(gap, 0, StagePenaltyByGap.Length - 1);
        return StagePenaltyByGap[index];
    }

    private static bool IsQiEffect(GongfaDefinition def)
    {
        return def != null && def.EffectLabel == "吸纳";
    }

    private static bool IsStoneEffect(GongfaDefinition def)
    {
        return def != null && def.EffectLabel == "提炼";
    }

    public static GongfaCost CalculateCost(GongfaDefinition def, int level)
    {
        if (def == null)
        {
            return GongfaCost.Empty;
        }

        var safeLevel = Mathf.Clamp(level, 0, MaxLevel);
        var multiplier = 1f + safeLevel * LevelCostFactor;
        var qi = (float)Math.Round(def.BaseQi * multiplier, 1, MidpointRounding.AwayFromZero);
        var stone = (float)Math.Round(def.BaseStone * multiplier, 1, MidpointRounding.AwayFromZero);
        return new GongfaCost(qi, stone);
    }
}

public readonly struct GongfaCost
{
    public static GongfaCost Empty => new GongfaCost(0, 0);

    public GongfaCost(float qi, float stone)
    {
        this.qi = qi;
        this.stone = stone;
    }

    public float qi { get; }
    public float stone { get; }
}
