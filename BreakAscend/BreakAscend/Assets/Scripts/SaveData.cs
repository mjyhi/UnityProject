// SaveData.cs
/// <summary>
/// PlayerPrefs 内部 JSON 对应的数据结构，包含资源、境界、系统等级与吐纳储能等信息。
/// </summary>
using System;

[Serializable]
public class SaveData
{
    public long lastUtcTicks;
    public long createdUtcTicks;

    public double qi;
    public double gold;
    public double power;
    public double breathQi;
    public double breathGold;
    public double breathPower;
    public double breathTimer;
    public double breathStoredSeconds;

    public int realmIndex;   // 0 = 斗气大陆
    public int stageIndex;   // 0-9
    public int subLevel;     // 1-10

    public bool martialUnlocked;
    public int martialLevel;
    public int[] martialSkillLevels;

    public bool battleArtUnlocked;
    public int battleArtLevel;
    public int[] battleArtSkillLevels;

    public bool flameUnlocked;
    public int flameLevel;
    public int[] flameSkillLevels;

    public bool sectUnlocked;
    public int sectLevel;
    public int[] sectSkillLevels;

    public bool titleUnlocked;
    public int titleLevel;
    public int[] titleSkillLevels;

    public bool inheritanceUnlocked;
    public int inheritanceLevel;
    public int[] inheritanceSkillLevels;

    public double legacyQiPct;
    public double legacyGoldPct;
    public double legacyPowerPct;

    public int version;
}
