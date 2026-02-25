using System;
using UnityEngine;

public sealed class Wallet : MonoBehaviour
{
    private const int DecimalPlaces = 1;
    private const float CompareEpsilon = 0.0001f;

    public event Action OnChanged;

    public float Qi { get; private set; }
    public float Stone { get; private set; }

    public void SetFromData(WalletData data)
    {
        if (data == null)
        {
            return;
        }

        Qi = Clamp(Round(data.qi));
        Stone = Clamp(Round(data.stone));
        OnChanged?.Invoke();
    }

    public WalletData ToData()
    {
        return new WalletData
        {
            qi = Round(Qi),
            stone = Round(Stone),
        };
    }

    public void AddQi(float amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Qi = Clamp(Round(Qi + amount));
        OnChanged?.Invoke();
    }

    public void AddStone(float amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Stone = Clamp(Round(Stone + amount));
        OnChanged?.Invoke();
    }

    public bool SpendQi(float amount)
    {
        if (amount <= 0)
        {
            return false;
        }

        amount = Round(amount);
        if (Qi + CompareEpsilon < amount)
        {
            return false;
        }

        Qi = Clamp(Round(Qi - amount));
        OnChanged?.Invoke();
        return true;
    }

    public bool SpendStone(float amount)
    {
        if (amount <= 0)
        {
            return false;
        }

        amount = Round(amount);
        if (Stone + CompareEpsilon < amount)
        {
            return false;
        }

        Stone = Clamp(Round(Stone - amount));
        OnChanged?.Invoke();
        return true;
    }

    private static float Round(float value)
    {
        return (float)Math.Round(value, DecimalPlaces, MidpointRounding.AwayFromZero);
    }

    private static float Clamp(float value)
    {
        return value < 0 ? 0 : value;
    }
}
