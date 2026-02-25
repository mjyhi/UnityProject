// UnlockManager.cs
/// <summary>
/// 负责处理武学/斗技/门派/头衔等系统的解锁条件，并同步读写存档。
/// IdleManager 调用 EvaluateUnlocks 时会按 GameConfig 中设定的阶段/层数更新状态。
/// </summary>
using System;
using UnityEngine;

public enum FeatureType
{
    Martial,
    BattleArt,
    Flame,
    Sect,
    Title,
    Inheritance
}

public class UnlockManager : MonoBehaviour
{
    [InspectorName("配置")]
    public GameConfig config;
    public bool MartialUnlocked { get; private set; }
    public bool BattleArtUnlocked { get; private set; }
    public bool FlameUnlocked { get; private set; }
    public bool SectUnlocked { get; private set; }
    public bool TitleUnlocked { get; private set; }
    public bool InheritanceUnlocked { get; private set; }

    public event Action OnUnlocksChanged;

    public void LoadFrom(SaveData data)
    {
        MartialUnlocked = data.martialUnlocked;
        BattleArtUnlocked = data.battleArtUnlocked;
        FlameUnlocked = data.flameUnlocked;
        SectUnlocked = data.sectUnlocked;
        TitleUnlocked = data.titleUnlocked;
        InheritanceUnlocked = data.inheritanceUnlocked;
    }

    public void WriteTo(SaveData data)
    {
        data.martialUnlocked = MartialUnlocked;
        data.battleArtUnlocked = BattleArtUnlocked;
        data.flameUnlocked = FlameUnlocked;
        data.sectUnlocked = SectUnlocked;
        data.titleUnlocked = TitleUnlocked;
        data.inheritanceUnlocked = InheritanceUnlocked;
    }

    public bool IsUnlocked(FeatureType feature)
    {
        return feature switch
        {
            FeatureType.Martial => MartialUnlocked,
            FeatureType.BattleArt => BattleArtUnlocked,
            FeatureType.Flame => FlameUnlocked,
            FeatureType.Sect => SectUnlocked,
            FeatureType.Title => TitleUnlocked,
            FeatureType.Inheritance => InheritanceUnlocked,
            _ => false
        };
    }

    public void EvaluateUnlocks(int stageIndex, int subLevel)
    {
        bool changed = false;
        if (!MartialUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockMartialAtStageIndex, config.unlockMartialAtSubLevel))
        {
            MartialUnlocked = true;
            changed = true;
        }

        if (!BattleArtUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockBattleArtAtStageIndex, config.unlockBattleArtAtSubLevel))
        {
            BattleArtUnlocked = true;
            changed = true;
        }

        if (!FlameUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockFlameAtStageIndex, config.unlockFlameAtSubLevel))
        {
            FlameUnlocked = true;
            changed = true;
        }

        if (!SectUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockSectAtStageIndex, config.unlockSectAtSubLevel))
        {
            SectUnlocked = true;
            changed = true;
        }

        if (!TitleUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockTitleAtStageIndex, config.unlockTitleAtSubLevel))
        {
            TitleUnlocked = true;
            changed = true;
        }

        if (!InheritanceUnlocked &&
            IsUnlockedStage(stageIndex, subLevel, config.unlockInheritanceAtStageIndex, config.unlockInheritanceAtSubLevel))
        {
            InheritanceUnlocked = true;
            changed = true;
        }

        if (changed)
            OnUnlocksChanged?.Invoke();
    }

    public void ResetAll()
    {
        bool changed = MartialUnlocked || BattleArtUnlocked || FlameUnlocked || SectUnlocked || TitleUnlocked || InheritanceUnlocked;
        MartialUnlocked = false;
        BattleArtUnlocked = false;
        FlameUnlocked = false;
        SectUnlocked = false;
        TitleUnlocked = false;
        InheritanceUnlocked = false;
        if (changed)
            OnUnlocksChanged?.Invoke();
    }

    private static bool IsUnlockedStage(int stageIndex, int subLevel, int targetStage, int targetSubLevel)
    {
        return stageIndex > targetStage || (stageIndex == targetStage && subLevel >= targetSubLevel);
    }
}
