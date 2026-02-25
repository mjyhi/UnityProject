// ModifierManager.cs
/// <summary>
/// 所有挂机收益加成都经过此处汇总：以 flat/pct 形式存储，并支持批量通知。
/// IdleManager 每次重建加成时会先 Suspend，再批量 Add，避免 UI 频繁刷新。
/// </summary>
using System;
using UnityEngine;

public class ModifierManager : MonoBehaviour
{
    // 产出加成：finalPerSec = basePerSec * (1 + pct) + flat
    public double qiPct, qiFlat;
    public double goldPct, goldFlat;
    public double powerPct, powerFlat;

    public event Action OnChanged;

    private int notificationDepth;
    private bool pendingNotify;

    public void ClearAll()
    {
        qiPct = qiFlat = 0;
        goldPct = goldFlat = 0;
        powerPct = powerFlat = 0;
        NotifyChanged();
    }

    public void Add(ResourceType type, double flat, double pct)
    {
        switch (type)
        {
            case ResourceType.Qi:
                qiFlat += flat; qiPct += pct; break;
            case ResourceType.Gold:
                goldFlat += flat; goldPct += pct; break;
            case ResourceType.Power:
                powerFlat += flat; powerPct += pct; break;
        }
        NotifyChanged();
    }

    public double ApplyPerSec(ResourceType type, double basePerSec)
    {
        switch (type)
        {
            case ResourceType.Qi: return basePerSec * (1.0 + qiPct) + qiFlat;
            case ResourceType.Gold: return basePerSec * (1.0 + goldPct) + goldFlat;
            case ResourceType.Power: return basePerSec * (1.0 + powerPct) + powerFlat;
            default: return basePerSec;
        }
    }

    public IDisposable SuspendNotifications()
    {
        return new NotificationScope(this);
    }

    private void BeginBatch()
    {
        notificationDepth++;
    }

    private void EndBatch()
    {
        if (notificationDepth <= 0)
        {
            notificationDepth = 0;
            return;
        }
        notificationDepth--;
        if (notificationDepth == 0 && pendingNotify)
        {
            pendingNotify = false;
            OnChanged?.Invoke();
        }
    }

    private void NotifyChanged()
    {
        if (notificationDepth > 0)
        {
            pendingNotify = true;
        }
        else
        {
            OnChanged?.Invoke();
        }
    }

    private readonly struct NotificationScope : IDisposable
    {
        private readonly ModifierManager owner;

        public NotificationScope(ModifierManager owner)
        {
            this.owner = owner;
            owner?.BeginBatch();
        }

        public void Dispose()
        {
            owner?.EndBatch();
        }
    }
}
