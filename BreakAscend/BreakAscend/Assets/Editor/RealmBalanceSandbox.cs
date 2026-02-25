#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

public static class RealmBalanceSandbox
{
    private const string DefaultConfigPath = "Assets/Data/GameConfig.asset";

    [MenuItem("PJXT/Balance/Print Douqi Curve")]
    public static void PrintDouqiCurve()
    {
        var config = AssetDatabase.LoadAssetAtPath<GameConfig>(DefaultConfigPath);
        if (!config)
        {
            Debug.LogError($"Failed to load GameConfig at {DefaultConfigPath}");
            return;
        }

        PrintRealmReport(config, 0);
    }

    [MenuItem("PJXT/Balance/Print All Realms")]
    public static void PrintAllRealmCurves()
    {
        var config = AssetDatabase.LoadAssetAtPath<GameConfig>(DefaultConfigPath);
        if (!config)
        {
            Debug.LogError($"Failed to load GameConfig at {DefaultConfigPath}");
            return;
        }

        if (config.realms == null || config.realms.Length == 0)
        {
            Debug.LogWarning("GameConfig has no realm definitions.");
            return;
        }

        for (int i = 0; i < config.realms.Length; i++)
        {
            PrintRealmReport(config, i);
        }
    }

    public static void PrintRealmReport(GameConfig config, int realmIndex)
    {
        var realm = config.GetRealm(realmIndex);
        if (realm == null)
        {
            Debug.LogError($"Realm index {realmIndex} is invalid.");
            return;
        }

        int stageCount = realm.stageTierMultipliers?.Length ?? RealmDefinition.SublevelsPerStage;
        double perSec = realm.baseEnergyPerSec;
        var sb = new StringBuilder();
        sb.AppendLine($"=== Realm Curve: {realm.displayName} (index {realmIndex}) ===");
        sb.AppendLine("Stage\tStageHours\tCumulativeHours\tCost@End");

        double cumulative = 0;
        for (int stage = 0; stage < stageCount; stage++)
        {
            double stageSeconds = 0;
            for (int sub = 1; sub <= RealmDefinition.SublevelsPerStage; sub++)
            {
                int localLevel = stage * RealmDefinition.SublevelsPerStage + (sub - 1);
                double tier = realm.GetStageTier(stage);
                double penalty = 1.0 + realm.subLevelPenaltySlope * (sub - 1);
                double late = realm.GetLateStageMultiplier(stage);
                double cost = realm.baseCost * tier * penalty * Mathf.Pow(realm.levelGrowth, localLevel) * late;
                if (sub == RealmDefinition.SublevelsPerStage)
                    cost *= realm.stageBreakMultiplier;

                double seconds = perSec > 0 ? cost / perSec : 0;
                stageSeconds += seconds;
                perSec *= realm.perSecGrowth;
            }

            cumulative += stageSeconds;
            string stageName = realm.GetStageName(stage);
            sb.AppendLine($"{stageName}\t{stageSeconds / 3600.0:F2}\t{cumulative / 3600.0:F2}\t{FmtNumber(realm, stage)}");
        }

        Debug.Log(sb.ToString());
    }

    private static string FmtNumber(RealmDefinition realm, int stageIndex)
    {
        double tier = realm.GetStageTier(stageIndex);
        double late = realm.GetLateStageMultiplier(stageIndex);
        double cost = realm.baseCost * tier * late;
        return cost.ToString("F0");
    }
}
#endif
