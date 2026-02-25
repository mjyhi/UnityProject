// IdleManager.cs
/// <summary>
/// 核心挂机循环：读取存档、维护吐纳储能、计算产出/加成、处理离线收益与突破。
/// 暴露给 UI 的各类事件（OnBreathChanged 等）也集中在此，便于其他系统复用。
/// </summary>
using System;
using UnityEngine;

public class IdleManager : MonoBehaviour
{
    [InspectorName("配置")]
    public GameConfig config;

    [InspectorName("存档")]
    public SaveManager save;
    [InspectorName("钱袋")]
    public Wallet wallet;
    [InspectorName("加成管理器")]
    public ModifierManager mods;
    [InspectorName("突破曲线")]
    public ProgressionManager prog;
    [InspectorName("解锁管理器")]
    public UnlockManager unlocks;

    [Header("纵向系统")]
    [InspectorName("武学")]
    public MartialSystem martial;
    [InspectorName("斗技")]
    public BattleArtSystem battleArts;
    [InspectorName("异火")]
    public FlameSystem flame;
    [InspectorName("门派")]
    public SectSystem sect;
    [InspectorName("头衔")]
    public TitleSystem title;
    [InspectorName("传承系统")]
    public InheritanceSystem inheritanceSystem;
    [InspectorName("破界感悟")]
    public LegacyManager legacySystem;

    public double QiPerSec { get; private set; }
    public double GoldPerSec { get; private set; }
    public double PowerPerSec { get; private set; }

    private const double BreathCycleSeconds = 5d;
    private const double SaveIntervalSeconds = 10d;

    private double breathTimer;
    private BreathStorage breathStorage;
    private double breathStoredSeconds;
    private double saveTimer;
    private bool saveDirty;
    private bool modifiersDirty = true;

    public event Action OnBreathChanged;

    private struct BreathStorage
    {
        public double qi;
        public double gold;
        public double power;

        public bool IsEmpty => qi <= 0 && gold <= 0 && power <= 0;

        public void Clear()
        {
            qi = gold = power = 0;
        }
    }

    /// <summary>
    /// 负责完成一次加载：注入各系统引用、读档、结算离线收益、建立事件链。
    /// </summary>
    private void Awake()
    {
        if (!save) save = GetComponent<SaveManager>();
        if (!wallet) wallet = GetComponent<Wallet>();
        if (!mods) mods = GetComponent<ModifierManager>();
        if (!prog) prog = GetComponent<ProgressionManager>();
        if (!unlocks) unlocks = GetComponent<UnlockManager>();
        if (!martial) martial = GetComponent<MartialSystem>();
        if (!battleArts) battleArts = GetComponent<BattleArtSystem>();
        if (!flame) flame = GetComponent<FlameSystem>();
        if (!sect) sect = GetComponent<SectSystem>();
        if (!title) title = GetComponent<TitleSystem>();
        if (!inheritanceSystem) inheritanceSystem = GetComponent<InheritanceSystem>();
        if (!legacySystem) legacySystem = GetComponent<LegacyManager>();
        if (!legacySystem) legacySystem = gameObject.AddComponent<LegacyManager>();
        // 1) 读档
        save.LoadOrCreate();

        // 2) 注入状态
        wallet.LoadFrom(save.Data);
        prog.LoadFrom(save.Data);
        unlocks.LoadFrom(save.Data);
        martial.LoadFrom(save.Data);
        battleArts?.LoadFrom(save.Data);
        flame?.LoadFrom(save.Data);
        sect?.LoadFrom(save.Data);
        title?.LoadFrom(save.Data);
        inheritanceSystem?.LoadFrom(save.Data);
        legacySystem?.LoadFrom(save.Data);
        breathStorage.qi = Math.Max(0, save.Data.breathQi);
        breathStorage.gold = Math.Max(0, save.Data.breathGold);
        breathStorage.power = Math.Max(0, save.Data.breathPower);
        breathTimer = Math.Max(0, Math.Min(BreathCycleSeconds, save.Data.breathTimer));
        breathStoredSeconds = Math.Max(0, save.Data.breathStoredSeconds);

        // 3) 结算离线收益
        ApplyOfflineEarnings();

        // 4) 订阅进度变化：用来解锁系统
        prog.OnProgressChanged += EvaluateUnlocks;
        prog.OnRealmChanged += EvaluateUnlocks;
        EvaluateUnlocks();
        SubscribeModifierEvents();
        NotifyBreathChanged();
    }

    private void OnDestroy()
    {
        if (prog != null)
        {
            prog.OnProgressChanged -= EvaluateUnlocks;
            prog.OnRealmChanged -= EvaluateUnlocks;
        }
        UnsubscribeModifierEvents();
    }

    private void Update()
    {
        double dt = Time.deltaTime;
        breathTimer += dt;
        saveTimer += dt;

        if (breathTimer >= BreathCycleSeconds)
        {
            double cycles = Math.Floor(breathTimer / BreathCycleSeconds);
            double secondsToProcess = cycles * BreathCycleSeconds;
            breathTimer -= secondsToProcess;
            TickBreathProduction(secondsToProcess);
        }

        if (saveTimer >= SaveIntervalSeconds)
        {
            saveTimer = 0;
            PersistState();
        }
    }

    /// <summary>
    /// 按离线时长累积吐纳周期，结果直接注入储能池，再标记存档需要保存。
    /// </summary>
    private void ApplyOfflineEarnings()
    {
        long last = save.Data.lastUtcTicks;
        long now = DateTime.UtcNow.Ticks;

        double seconds = (now - last) / (double)TimeSpan.TicksPerSecond;
        if (seconds <= 0) return;

        seconds = Math.Min(seconds, config.offlineCapSeconds);

        double total = breathTimer + seconds;
        double cycles = Math.Floor(total / BreathCycleSeconds);
        if (cycles > 0)
        {
            double produceSeconds = cycles * BreathCycleSeconds;
            TickBreathProduction(produceSeconds);
        }
        breathTimer = total - Math.Floor(total / BreathCycleSeconds) * BreathCycleSeconds;
        MarkSaveDirty();
        PersistState(true);
        save.SaveNow();
    }

    /// <summary>
    /// UI 点击突破按钮的入口：先收菜，再尝试升级或破界。
    /// </summary>
    public void OnBreakthroughButton()
    {
        CollectBreath();

        if (prog != null && prog.IsAtRealmCap)
        {
            return;
        }

        if (prog.CanBreakRealm)
        {
            PerformRealmBreak();
        }
        else
        {
            if (prog.TryLevelUp(wallet))
            {
                MarkSaveDirty();
            }
        }
    }

    /// <summary>
    /// 真正的破界流程：折算系统加成、重置所有系统/储能、写档并进入下一界面。
    /// </summary>
    private void PerformRealmBreak()
    {
        if (!prog.CanBreakRealm) return;

        CollectBreath();

        double qiBonus = 0;
        double goldBonus = 0;
        double powerBonus = 0;

        if (martial)
        {
            martial.GetPercentBonuses(out double mQi, out double mGold, out double mPower);
            qiBonus += mQi;
            goldBonus += mGold;
            powerBonus += mPower;
        }
        if (battleArts)
        {
            battleArts.GetPercentBonuses(out double bQi, out double bGold, out double bPower);
            qiBonus += bQi;
            goldBonus += bGold;
            powerBonus += bPower;
        }
        if (flame)
        {
            flame.GetPercentBonuses(out double fQi, out double fGold, out double fPower);
            qiBonus += fQi;
            goldBonus += fGold;
            powerBonus += fPower;
        }
        if (sect)
        {
            sect.GetPercentBonuses(out double sQi, out double sGold, out double sPower);
            qiBonus += sQi;
            goldBonus += sGold;
            powerBonus += sPower;
        }
        if (title)
        {
            title.GetPercentBonuses(out double tQi, out double tGold, out double tPower);
            qiBonus += tQi;
            goldBonus += tGold;
            powerBonus += tPower;
        }
        if (inheritanceSystem)
        {
            inheritanceSystem.GetPercentBonuses(out double iQi, out double iGold, out double iPower);
            qiBonus += iQi;
            goldBonus += iGold;
            powerBonus += iPower;
        }

        double ratio = Math.Max(0, config.legacyConversionRatio);
        legacySystem?.AddPermanentBonus(qiBonus * ratio, goldBonus * ratio, powerBonus * ratio);

        martial.ResetSystem();
        battleArts?.ResetSystem();
        flame?.ResetSystem();
        sect?.ResetSystem();
        title?.ResetSystem();
        inheritanceSystem?.ResetSystem();
        unlocks.ResetAll();
        breathStorage.Clear();
        breathTimer = 0;
        breathStoredSeconds = 0;
        MarkModifiersDirty();
        NotifyBreathChanged();

        wallet.ResetAll();
        prog.BreakToNextRealm();
        EvaluateUnlocks();

        PersistState(true);
        save.SaveNow();
    }

    private void EvaluateUnlocks()
    {
        unlocks.EvaluateUnlocks(prog.StageIndex, prog.SubLevel);
        MarkSaveDirty();
    }

    public double GetTotalBonusPct(ResourceType type)
    {
        double pct = 0;
        if (mods != null)
        {
            switch (type)
            {
                case ResourceType.Qi: pct += mods.qiPct; break;
                case ResourceType.Gold: pct += mods.goldPct; break;
                case ResourceType.Power: pct += mods.powerPct; break;
            }
        }

        if (legacySystem != null)
        {
            switch (type)
            {
                case ResourceType.Qi: pct += legacySystem.QiPct; break;
                case ResourceType.Gold: pct += legacySystem.GoldPct; break;
                case ResourceType.Power: pct += legacySystem.PowerPct; break;
            }
        }

        return pct;
    }

    private void SubscribeModifierEvents()
    {
        if (martial) martial.OnChanged += MarkModifiersDirty;
        if (battleArts) battleArts.OnChanged += MarkModifiersDirty;
        if (flame) flame.OnChanged += MarkModifiersDirty;
        if (sect) sect.OnChanged += MarkModifiersDirty;
        if (title) title.OnChanged += MarkModifiersDirty;
        if (inheritanceSystem) inheritanceSystem.OnChanged += MarkModifiersDirty;
        if (legacySystem) legacySystem.OnChanged += MarkModifiersDirty;
    }

    private void UnsubscribeModifierEvents()
    {
        if (martial) martial.OnChanged -= MarkModifiersDirty;
        if (battleArts) battleArts.OnChanged -= MarkModifiersDirty;
        if (flame) flame.OnChanged -= MarkModifiersDirty;
        if (sect) sect.OnChanged -= MarkModifiersDirty;
        if (title) title.OnChanged -= MarkModifiersDirty;
        if (inheritanceSystem) inheritanceSystem.OnChanged -= MarkModifiersDirty;
        if (legacySystem) legacySystem.OnChanged -= MarkModifiersDirty;
    }

    private void MarkModifiersDirty()
    {
        modifiersDirty = true;
    }

    /// <summary>
    /// 根据各系统最新等级重建所有收益修正，默认使用批量通知避免重复刷新。
    /// </summary>
    private void RebuildModifiers()
    {
        if (!modifiersDirty) return;
        modifiersDirty = false;
        if (!mods) return;

        using (mods.SuspendNotifications())
        {
            mods.ClearAll();
            martial?.ApplyModifiers(mods);
            battleArts?.ApplyModifiers(mods);
            flame?.ApplyModifiers(mods);
            sect?.ApplyModifiers(mods);
            title?.ApplyModifiers(mods);
            inheritanceSystem?.ApplyModifiers(mods);
            legacySystem?.ApplyModifiers(mods);
        }
    }

    private void TickBreathProduction(double seconds)
    {
        if (seconds <= 0) return;

        RebuildModifiers();

        double baseQi = prog.BaseQiPerSec;
        double baseGold = prog.BaseGoldPerSec;
        double basePower = prog.BasePowerPerSec;

        double qiPerSec = mods.ApplyPerSec(ResourceType.Qi, baseQi);
        double goldPerSec = mods.ApplyPerSec(ResourceType.Gold, baseGold);
        double powerPerSec = mods.ApplyPerSec(ResourceType.Power, basePower);

        QiPerSec = qiPerSec;
        GoldPerSec = goldPerSec;
        PowerPerSec = powerPerSec;

        breathStorage.qi += qiPerSec * seconds;
        breathStorage.gold += goldPerSec * seconds;
        breathStorage.power += powerPerSec * seconds;
        breathStoredSeconds += seconds;

        MarkSaveDirty();
        NotifyBreathChanged();
    }

    public void CollectBreath()
    {
        if (breathStorage.IsEmpty) return;

        using (wallet.SuspendNotifications())
        {
            if (breathStorage.qi > 0) wallet.Add(ResourceType.Qi, breathStorage.qi);
            if (breathStorage.gold > 0) wallet.Add(ResourceType.Gold, breathStorage.gold);
            if (breathStorage.power > 0) wallet.Add(ResourceType.Power, breathStorage.power);
        }

        breathStorage.Clear();
        breathStoredSeconds = 0;
        MarkSaveDirty();
        NotifyBreathChanged();
    }

    public double BreathProgressSeconds => breathTimer;
    public double BreathCycleDuration => BreathCycleSeconds;
    public double BreathProgressNormalized => Math.Min(1d, Math.Max(0d, breathTimer / BreathCycleSeconds));
    public double StoredQi => breathStorage.qi;
    public double StoredGold => breathStorage.gold;
    public double StoredPower => breathStorage.power;
    public double StoredSeconds => breathStoredSeconds;

    private void NotifyBreathChanged()
    {
        OnBreathChanged?.Invoke();
    }

    private void MarkSaveDirty()
    {
        saveDirty = true;
    }

    private void PersistState(bool force = false)
    {
        if (!force && !saveDirty) return;
        saveDirty = false;

        wallet.WriteTo(save.Data);
        prog.WriteTo(save.Data);
        unlocks.WriteTo(save.Data);
        martial.WriteTo(save.Data);
        battleArts?.WriteTo(save.Data);
        flame?.WriteTo(save.Data);
        sect?.WriteTo(save.Data);
        title?.WriteTo(save.Data);
        inheritanceSystem?.WriteTo(save.Data);
        legacySystem?.WriteTo(save.Data);
        save.Data.breathQi = breathStorage.qi;
        save.Data.breathGold = breathStorage.gold;
        save.Data.breathPower = breathStorage.power;
        save.Data.breathTimer = breathTimer;
        save.Data.breathStoredSeconds = breathStoredSeconds;
        save.Data.lastUtcTicks = DateTime.UtcNow.Ticks;
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            PersistState(true);
            save.SaveNow();
        }
    }

    private void OnApplicationQuit()
    {
        PersistState(true);
        save.SaveNow();
    }
}
