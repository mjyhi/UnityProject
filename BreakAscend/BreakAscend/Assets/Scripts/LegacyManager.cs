// LegacyManager.cs
/// <summary>
/// 破界后带入下一界面的永久加成，独立于 SkillSystemBase，提供简单的累计与 Modifier 输出。
/// </summary>
using System;
using UnityEngine;

public class LegacyManager : MonoBehaviour
{
    public double QiPct { get; private set; }
    public double GoldPct { get; private set; }
    public double PowerPct { get; private set; }

    public event Action OnChanged;

    public void LoadFrom(SaveData data)
    {
        QiPct = Math.Max(0, data.legacyQiPct);
        GoldPct = Math.Max(0, data.legacyGoldPct);
        PowerPct = Math.Max(0, data.legacyPowerPct);
        OnChanged?.Invoke();
    }

    public void WriteTo(SaveData data)
    {
        data.legacyQiPct = QiPct;
        data.legacyGoldPct = GoldPct;
        data.legacyPowerPct = PowerPct;
    }

    public void AddPermanentBonus(double qiPct, double goldPct, double powerPct)
    {
        QiPct += Math.Max(0, qiPct);
        GoldPct += Math.Max(0, goldPct);
        PowerPct += Math.Max(0, powerPct);
        OnChanged?.Invoke();
    }

    public void ApplyModifiers(ModifierManager mods)
    {
        if (QiPct > 0) mods.Add(ResourceType.Qi, flat: 0, pct: QiPct);
        if (GoldPct > 0) mods.Add(ResourceType.Gold, flat: 0, pct: GoldPct);
        if (PowerPct > 0) mods.Add(ResourceType.Power, flat: 0, pct: PowerPct);
    }
}
