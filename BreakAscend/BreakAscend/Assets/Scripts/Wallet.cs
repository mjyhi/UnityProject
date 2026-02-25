// Wallet.cs
/// <summary>
/// 玩家资源仓：维护斗气/金币/战斗力三种数值，并提供批量通知能力，方便在同一帧内合并多次增减。
/// </summary>
using System;
using UnityEngine;

public enum ResourceType { Qi, Gold, Power }

public class Wallet : MonoBehaviour
{
    public double Qi { get; private set; }
    public double Gold { get; private set; }
    public double Power { get; private set; }

    public event Action OnChanged;

    private int notificationDepth;
    private bool pendingNotify;

    public void LoadFrom(SaveData data)
    {
        Qi = Math.Max(0, data.qi);
        Gold = Math.Max(0, data.gold);
        Power = Math.Max(0, data.power);
        NotifyChanged();
    }

    public void WriteTo(SaveData data)
    {
        data.qi = Qi;
        data.gold = Gold;
        data.power = Power;
    }

    public void Add(ResourceType type, double amount)
    {
        if (amount <= 0) return;
        switch (type)
        {
            case ResourceType.Qi: Qi += amount; break;
            case ResourceType.Gold: Gold += amount; break;
            case ResourceType.Power: Power += amount; break;
        }
        NotifyChanged();
    }

    public bool TrySpend(ResourceType type, double amount)
    {
        if (amount <= 0) return true;
        switch (type)
        {
            case ResourceType.Qi:
                if (Qi < amount) return false;
                Qi -= amount; break;
            case ResourceType.Gold:
                if (Gold < amount) return false;
                Gold -= amount; break;
            case ResourceType.Power:
                if (Power < amount) return false;
                Power -= amount; break;
        }
        NotifyChanged();
        return true;
    }

    public void ResetAll()
    {
        Qi = 0;
        Gold = 0;
        Power = 0;
        NotifyChanged();
    }

    /// <summary>
    /// 暂停 OnChanged 回调，以便将多次增减合并为一次通知。
    /// 使用方式：using (wallet.SuspendNotifications()) { ... }
    /// </summary>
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
            return;
        }
        OnChanged?.Invoke();
    }

    private readonly struct NotificationScope : IDisposable
    {
        private readonly Wallet owner;

        public NotificationScope(Wallet owner)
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
