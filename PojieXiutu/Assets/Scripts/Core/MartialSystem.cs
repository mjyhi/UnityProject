using UnityEngine;

public sealed class MartialSystem : MonoBehaviour
{
    public const int MaxLevel = 10;

    public int Level { get; private set; }

    public void SetFromData(MartialData data)
    {
        if (data == null)
        {
            return;
        }

        Level = Mathf.Clamp(data.level, 0, MaxLevel);
    }

    public MartialData ToData()
    {
        return new MartialData
        {
            level = Level,
        };
    }

    public float GetUpgradeCost()
    {
        return 150 + Level * 120;
    }

    public bool CanUpgrade(Wallet wallet)
    {
        if (wallet == null || Level >= MaxLevel)
        {
            return false;
        }

        return wallet.Qi >= GetUpgradeCost();
    }

    public bool TryUpgrade(Wallet wallet)
    {
        if (wallet == null || Level >= MaxLevel)
        {
            return false;
        }

        var cost = GetUpgradeCost();
        if (!wallet.SpendQi(cost))
        {
            return false;
        }

        Level += 1;
        return true;
    }
}
