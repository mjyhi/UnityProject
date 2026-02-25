using System;

[Serializable]
public sealed class SaveData
{
    public int version = 1;
    public bool dirty;
    public WalletData wallet = new WalletData();
    public ProgressionData progression = new ProgressionData();
    public IdleData idle = new IdleData();
    public MartialData martial = new MartialData();
    public GongfaData gongfa = new GongfaData();
}

[Serializable]
public sealed class WalletData
{
    public float qi;
    public float stone;
}

[Serializable]
public sealed class ProgressionData
{
    public int realmId = 1;
    public int stageIndex = 1;
    public int sublevel = 1;
    public long cultivationDays;
}

[Serializable]
public sealed class IdleData
{
    public double retreatSeconds;
    public long lastUtcTicks;
}

[Serializable]
public sealed class MartialData
{
    public int level;
}

[Serializable]
public sealed class GongfaData
{
    public int[] levels = new int[GongfaCatalog.Count];
}
