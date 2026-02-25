// ProgressionManager.cs
/// <summary>
/// 维护境界与小层数、计算基础产出以及突破消耗，是 IdleManager 与 UI 共用的数据源。
/// </summary>
using System;
using UnityEngine;

public class ProgressionManager : MonoBehaviour, IProgressionProvider
{
    [InspectorName("配置")]
    public GameConfig config;

    public int RealmIndex { get; private set; } // 0=斗气大陆
    public int StageIndex { get; private set; } // 0-9
    public int SubLevel { get; private set; }   // 1-10

    public event Action OnProgressChanged;
    public event Action OnRealmChanged;

    public int StageCount
    {
        get
        {
            var realm = CurrentRealm;
            if (realm.stageNames != null && realm.stageNames.Length > 0) return realm.stageNames.Length;
            if (realm.stageTierMultipliers != null && realm.stageTierMultipliers.Length > 0) return realm.stageTierMultipliers.Length;
            return RealmDefinition.SublevelsPerStage;
        }
    }

    public int LocalLevel => StageIndex * RealmDefinition.SublevelsPerStage + (SubLevel - 1);
    public int TotalLevel => RealmIndex * StageCount * RealmDefinition.SublevelsPerStage + LocalLevel;
    public RealmDefinition CurrentRealm => config ? config.GetRealm(RealmIndex) : RealmDefinition.CreateDefaultDouqi();
    public bool CanBreakRealm => HasNextRealm && HasCompletedCurrentRealm;
    public bool IsAtRealmCap => !HasNextRealm && HasCompletedCurrentRealm;
    public bool HasNextRealm => RealmIndex < GetMaxRealmIndex();

    private double baseQiPerSec;
    private double baseGoldPerSec;
    private double basePowerPerSec;

    public void LoadFrom(SaveData data)
    {
        RealmIndex = Mathf.Max(0, data.realmIndex);
        RealmIndex = Mathf.Min(RealmIndex, GetMaxRealmIndex());
        StageIndex = data.stageIndex;
        SubLevel = data.subLevel;
        ClampToRealmBounds();
        RecalculateBasePerSec();
        OnProgressChanged?.Invoke();
    }

    public void WriteTo(SaveData data)
    {
        data.realmIndex = RealmIndex;
        data.stageIndex = StageIndex;
        data.subLevel = SubLevel;
    }

    public double GetBasePerSec(ResourceType type)
    {
        return type switch
        {
            ResourceType.Qi => baseQiPerSec,
            ResourceType.Gold => baseGoldPerSec,
            ResourceType.Power => basePowerPerSec,
            _ => 0
        };
    }

    public double BaseQiPerSec => baseQiPerSec;
    public double BaseGoldPerSec => baseGoldPerSec;
    public double BasePowerPerSec => basePowerPerSec;

    public double GetNextCostQi()
    {
        var realm = CurrentRealm;
        double stageTier = realm.GetStageTier(StageIndex);
        double penalty = 1.0 + realm.subLevelPenaltySlope * (SubLevel - 1);
        double baseCost = realm.baseCost * stageTier * penalty * Math.Pow(realm.levelGrowth, LocalLevel);

        baseCost *= realm.GetLateStageMultiplier(StageIndex);

        bool isStageBreak = (SubLevel == RealmDefinition.SublevelsPerStage);
        if (isStageBreak) baseCost *= realm.stageBreakMultiplier;

        return baseCost;
    }

    public bool TryLevelUp(Wallet wallet)
    {
        double cost = GetNextCostQi();
        if (!wallet.TrySpend(ResourceType.Qi, cost)) return false;

        if (SubLevel < RealmDefinition.SublevelsPerStage)
        {
            SubLevel += 1;
        }
        else
        {
            // 大境界突破
            if (StageIndex < StageCount - 1)
            {
                StageIndex += 1;
                SubLevel = 1;
            }
            else
            {
                // 到达该界面顶点，不再继续
                SubLevel = RealmDefinition.SublevelsPerStage;
            }
        }

        RecalculateBasePerSec();
        OnProgressChanged?.Invoke();
        return true;
    }

    public string GetStageDisplayName()
    {
        return CurrentRealm.GetStageName(StageIndex);
    }

    public bool HasReached(int targetStageIndex, int targetSubLevel)
    {
        if (StageIndex > targetStageIndex) return true;
        if (StageIndex < targetStageIndex) return false;
        return SubLevel >= Mathf.Max(1, targetSubLevel);
    }

    private void ClampToRealmBounds()
    {
        StageIndex = Mathf.Clamp(StageIndex, 0, StageCount - 1);
        SubLevel = Mathf.Clamp(SubLevel, 1, RealmDefinition.SublevelsPerStage);
    }

    public void BreakToNextRealm()
    {
        if (!CanBreakRealm) return;
        RealmIndex += 1;
        StageIndex = 0;
        SubLevel = 1;
        ClampToRealmBounds();
        RecalculateBasePerSec();
        OnRealmChanged?.Invoke();
        OnProgressChanged?.Invoke();
    }

    private void RecalculateBasePerSec()
    {
        var realm = CurrentRealm;
        double mul = Math.Pow(realm.perSecGrowth, LocalLevel);
        baseQiPerSec = realm.baseEnergyPerSec * mul;
        baseGoldPerSec = realm.baseGoldPerSec * mul;
        basePowerPerSec = realm.basePowerPerSec * mul;
    }

    private bool HasCompletedCurrentRealm => StageIndex >= StageCount - 1 && SubLevel >= RealmDefinition.SublevelsPerStage;

    private int GetMaxRealmIndex()
    {
        if (config && config.realms != null && config.realms.Length > 0)
        {
            for (int i = config.realms.Length - 1; i >= 0; i--)
            {
                if (config.realms[i] != null)
                {
                    return i;
                }
            }
        }
        return 0;
    }

#if UNITY_EDITOR
    /// <summary>
    /// 编辑器调试入口：强制设置境界并刷新所有派生数据。
    /// </summary>
    public void DebugSetProgress(int realmIndex, int stageIndex, int subLevel)
    {
        realmIndex = Mathf.Clamp(realmIndex, 0, GetMaxRealmIndex());
        RealmIndex = realmIndex;
        StageIndex = stageIndex;
        SubLevel = subLevel;
        ClampToRealmBounds();
        RecalculateBasePerSec();
        OnProgressChanged?.Invoke();
    }
#endif
}
