using UnityEngine;

public sealed class IdleManager : MonoBehaviour
{
    public const double TickSeconds = 5.0;
    public const double OfflineCapSeconds = 8 * 60 * 60;

    private static readonly long[,] QiBaseTable =
    {
        { 1, 1, 2, 2, 2, 3, 3, 3, 3, 4 },
        { 5, 5, 6, 6, 8, 9, 10, 12, 14, 18 },
        { 20, 24, 29, 35, 40, 45, 50, 55, 60, 68 },
        { 75, 80, 88, 96, 105, 115, 125, 135, 150, 175 },
        { 180, 186, 195, 205, 215, 228, 244, 260, 280, 315 },
        { 330, 350, 370, 390, 410, 435, 460, 485, 520, 580 },
        { 600, 630, 665, 700, 735, 775, 815, 855, 915, 1000 },
        { 1100, 1200, 1300, 1400, 1500, 1750, 1925, 2100, 2350, 2800 },
        { 3000, 3150, 3300, 3500, 3700, 4000, 4300, 4700, 5200, 6000 },
        { 6500, 6500, 6500, 7000, 7000, 7000, 8000, 8000, 8000, 10000 },
    };

    private static readonly long[,] StoneBaseTable =
    {
        { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 },
        { 13, 15, 17, 19, 21, 23, 25, 27, 29, 31 },
        { 39, 42, 45, 48, 51, 54, 57, 60, 63, 66 },
        { 83, 87, 91, 95, 99, 103, 107, 111, 115, 119 },
        { 149, 154, 159, 164, 169, 174, 179, 184, 189, 194 },
        { 243, 249, 255, 261, 267, 273, 279, 285, 291, 297 },
        { 372, 379, 386, 393, 400, 407, 414, 421, 428, 435 },
        { 544, 552, 560, 568, 576, 584, 592, 600, 608, 616 },
        { 770, 779, 788, 797, 806, 815, 824, 833, 842, 851 },
        { 1064, 1074, 1084, 1094, 1104, 1114, 1124, 1134, 1144, 1154 },
    };

    private Wallet _wallet;
    private ProgressionManager _progression;
    private GongfaSystem _gongfa;

    private double _retreatSeconds;
    private long _lastUtcTicks;
    private ServerTimeService _timeService;
    private bool _useServerTimeForRetreat = true;

    public void Init(Wallet wallet, ProgressionManager progression, ServerTimeService timeService, GongfaSystem gongfa, bool useServerTimeForRetreat = true)
    {
        _wallet = wallet;
        _progression = progression;
        _timeService = timeService;
        _gongfa = gongfa;
        _useServerTimeForRetreat = useServerTimeForRetreat;

        if (_timeService != null && _useServerTimeForRetreat)
        {
            _timeService.OnTimeSynced += HandleTimeSynced;
            if (_timeService.HasTime)
            {
                ApplyOfflineDelta(_timeService.LastUtcTicks);
            }
        }
    }

    public void SetFromData(IdleData data)
    {
        if (data == null)
        {
            return;
        }

        _retreatSeconds = data.retreatSeconds;
        _lastUtcTicks = data.lastUtcTicks;
    }

    public IdleData ToData()
    {
        return new IdleData
        {
            retreatSeconds = _retreatSeconds,
            lastUtcTicks = _lastUtcTicks,
        };
    }

    private void Update()
    {
        if (_progression == null)
        {
            return;
        }

        if (_timeService != null && _useServerTimeForRetreat)
        {
            var estimatedTicks = _timeService.GetEstimatedUtcTicks();
            if (estimatedTicks > 0)
            {
                ApplyOfflineDelta(estimatedTicks);
            }
            return;
        }

        _retreatSeconds += Time.unscaledDeltaTime;
    }

    public void Collect()
    {
        if (_wallet == null)
        {
            return;
        }

        var effectiveSeconds = GetEffectiveSeconds();
        if (effectiveSeconds <= 0)
        {
            return;
        }

        var qiGain = RoundToOne(effectiveSeconds * GetQiPerSecond());
        var stoneGain = RoundToOne(effectiveSeconds * GetStonePerSecond());

        if (qiGain > 0)
        {
            _wallet.AddQi(qiGain);
        }

        if (stoneGain > 0)
        {
            _wallet.AddStone(stoneGain);
        }

        var days = (long)(effectiveSeconds / TickSeconds);
        if (days > 0)
        {
            _progression.AddCultivationDays(days);
        }

        _retreatSeconds -= effectiveSeconds;
    }

    public double GetQiPerSecond()
    {
        if (_progression == null)
        {
            return 0;
        }

        var baseRate = GetTableValue(QiBaseTable, _progression.StageIndex, _progression.Sublevel);
        var bonus = _gongfa != null ? _gongfa.GetActiveQiBonusPercent(_progression) : 0f;
        return baseRate * (1d + bonus / 100d);
    }

    public double GetStonePerSecond()
    {
        if (_progression == null)
        {
            return 0;
        }

        var baseRate = GetTableValue(StoneBaseTable, _progression.StageIndex, _progression.Sublevel);
        var bonus = _gongfa != null ? _gongfa.GetActiveStoneBonusPercent(_progression) : 0f;
        return baseRate * (1d + bonus / 100d);
    }

    public long GetPendingDays()
    {
        return (long)(GetEffectiveSeconds() / TickSeconds);
    }

    public float GetCollectableQi()
    {
        var effectiveSeconds = GetEffectiveSeconds();
        return effectiveSeconds <= 0 ? 0 : RoundToOne(effectiveSeconds * GetQiPerSecond());
    }

    public float GetCollectableStone()
    {
        var effectiveSeconds = GetEffectiveSeconds();
        return effectiveSeconds <= 0 ? 0 : RoundToOne(effectiveSeconds * GetStonePerSecond());
    }

    private double GetEffectiveSeconds()
    {
        return System.Math.Floor(_retreatSeconds / TickSeconds) * TickSeconds;
    }

    private static long GetTableValue(long[,] table, int stageIndex, int sublevel)
    {
        var stage = Mathf.Clamp(stageIndex, 1, 10) - 1;
        var level = Mathf.Clamp(sublevel, 1, 10) - 1;
        return table[stage, level];
    }

    private static float RoundToOne(double value)
    {
        return (float)System.Math.Round(value, 1, System.MidpointRounding.AwayFromZero);
    }

    private void HandleTimeSynced(long utcTicks)
    {
        ApplyOfflineDelta(utcTicks);
    }

    private void ApplyOfflineDelta(long utcTicks)
    {
        if (utcTicks <= 0)
        {
            return;
        }

        if (_lastUtcTicks <= 0)
        {
            _lastUtcTicks = utcTicks;
            return;
        }

        var deltaTicks = utcTicks - _lastUtcTicks;
        if (deltaTicks <= 0)
        {
            _lastUtcTicks = utcTicks;
            return;
        }

        var deltaSeconds = deltaTicks / (double)System.TimeSpan.TicksPerSecond;
        if (deltaSeconds > OfflineCapSeconds)
        {
            deltaSeconds = OfflineCapSeconds;
        }

        _retreatSeconds += deltaSeconds;
        _lastUtcTicks = utcTicks;
    }
}
