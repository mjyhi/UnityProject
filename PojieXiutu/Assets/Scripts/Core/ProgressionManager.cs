using UnityEngine;

public sealed class ProgressionManager : MonoBehaviour
{
    public const int MaxStage = 10;
    public const int MaxSublevel = 10;

    private static readonly string[] StageNames =
    {
        "炼气",
        "筑基",
        "金丹",
        "元婴",
        "化神",
        "通虚",
        "合体",
        "大乘",
        "渡劫",
        "飞升",
    };

    public int RealmId { get; private set; } = 1;
    public int StageIndex { get; private set; } = 1;
    public int Sublevel { get; private set; } = 1;
    public long CultivationDays { get; private set; }

    public void SetFromData(ProgressionData data)
    {
        if (data == null)
        {
            return;
        }

        RealmId = Mathf.Max(1, data.realmId);
        StageIndex = Mathf.Clamp(data.stageIndex, 1, MaxStage);
        Sublevel = Mathf.Clamp(data.sublevel, 1, MaxSublevel);
        CultivationDays = System.Math.Max(0L, data.cultivationDays);
    }

    public ProgressionData ToData()
    {
        return new ProgressionData
        {
            realmId = RealmId,
            stageIndex = StageIndex,
            sublevel = Sublevel,
            cultivationDays = CultivationDays,
        };
    }

    public void AddCultivationDays(long days)
    {
        if (days <= 0)
        {
            return;
        }

        CultivationDays += days;
    }

    public float GetBreakCost()
    {
        if (IsMaxRealm())
        {
            return 0;
        }

        var stageFactor = (StageIndex - 1) * 120;
        var subFactor = (Sublevel - 1) * 30;
        return 200 + stageFactor + subFactor;
    }

    public bool CanBreak(float currentQi)
    {
        if (IsMaxRealm())
        {
            return false;
        }

        return currentQi >= GetBreakCost();
    }

    public bool TryBreakthrough(Wallet wallet)
    {
        if (wallet == null || IsMaxRealm())
        {
            return false;
        }

        var cost = GetBreakCost();
        if (!wallet.SpendQi(cost))
        {
            return false;
        }

        Sublevel += 1;
        if (Sublevel > MaxSublevel)
        {
            Sublevel = 1;
            StageIndex = Mathf.Clamp(StageIndex + 1, 1, MaxStage);
        }

        return true;
    }

    public bool IsMaxRealm()
    {
        return StageIndex >= MaxStage && Sublevel >= MaxSublevel;
    }

    public string GetRealmDisplay()
    {
        return "人界";
    }

    public string GetStageDisplay()
    {
        var index = Mathf.Clamp(StageIndex, 1, StageNames.Length) - 1;
        return StageNames[index];
    }
}
