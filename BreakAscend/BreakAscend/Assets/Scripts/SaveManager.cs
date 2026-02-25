// SaveManager.cs
/// <summary>
/// 统一的本地存档入口：负责 JSON 读写、默认值初始化以及关键字段的合法性校验。
/// 当前版本 key = PJXT_SAVE_V1，后续若升级需在此处处理迁移。
/// </summary>
using System;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private const string Key = "PJXT_SAVE_V1";
    private const int CurrentVersion = 5;

    public SaveData Data { get; private set; } = new SaveData();

    public void LoadOrCreate()
    {
        if (PlayerPrefs.HasKey(Key))
        {
            var json = PlayerPrefs.GetString(Key);
            Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }
        else
        {
            Data = NewGame();
        }

        if (Data == null) Data = NewGame();
        if (Data.version <= 0) Data.version = 1;

        ApplyMigrations();

        if (Data.realmIndex < 0) Data.realmIndex = 0;
        if (Data.stageIndex < 0) Data.stageIndex = 0;
        if (Data.subLevel <= 0) Data.subLevel = 1;

        if (Data.martialLevel < 0) Data.martialLevel = 0;
        if (Data.martialSkillLevels == null) Data.martialSkillLevels = Array.Empty<int>();
        if (Data.battleArtLevel < 0) Data.battleArtLevel = 0;
        if (Data.battleArtSkillLevels == null) Data.battleArtSkillLevels = Array.Empty<int>();
        if (Data.flameLevel < 0) Data.flameLevel = 0;
        if (Data.flameSkillLevels == null) Data.flameSkillLevels = Array.Empty<int>();
        if (Data.sectLevel < 0) Data.sectLevel = 0;
        if (Data.sectSkillLevels == null) Data.sectSkillLevels = Array.Empty<int>();
        if (Data.titleLevel < 0) Data.titleLevel = 0;
        if (Data.titleSkillLevels == null) Data.titleSkillLevels = Array.Empty<int>();
        if (Data.inheritanceLevel < 0) Data.inheritanceLevel = 0;
        if (Data.inheritanceSkillLevels == null) Data.inheritanceSkillLevels = Array.Empty<int>();
        if (Data.breathQi < 0) Data.breathQi = 0;
        if (Data.breathGold < 0) Data.breathGold = 0;
        if (Data.breathPower < 0) Data.breathPower = 0;
        if (Data.breathTimer < 0 || Data.breathTimer > 5f) Data.breathTimer = 0;
        if (Data.breathStoredSeconds < 0) Data.breathStoredSeconds = 0;
        if (Data.legacyQiPct < 0) Data.legacyQiPct = 0;
        if (Data.legacyGoldPct < 0) Data.legacyGoldPct = 0;
        if (Data.legacyPowerPct < 0) Data.legacyPowerPct = 0;

        if (Data.lastUtcTicks <= 0)
            Data.lastUtcTicks = DateTime.UtcNow.Ticks;
        if (Data.createdUtcTicks <= 0)
            Data.createdUtcTicks = DateTime.UtcNow.Ticks;
    }

    public void SaveNow()
    {
        Data.version = CurrentVersion;
        Data.lastUtcTicks = DateTime.UtcNow.Ticks;
        var json = JsonUtility.ToJson(Data);
        PlayerPrefs.SetString(Key, json);
        PlayerPrefs.Save();
    }

    private SaveData NewGame()
    {
        return new SaveData
        {
            lastUtcTicks = DateTime.UtcNow.Ticks,
            createdUtcTicks = DateTime.UtcNow.Ticks,
            qi = 0,
            gold = 0,
            power = 0,
            realmIndex = 0,
            stageIndex = 0,
            subLevel = 1,
            martialUnlocked = false,
            martialLevel = 0,
            martialSkillLevels = Array.Empty<int>(),
            battleArtUnlocked = false,
            battleArtLevel = 0,
            battleArtSkillLevels = Array.Empty<int>(),
            flameUnlocked = false,
            flameLevel = 0,
            flameSkillLevels = Array.Empty<int>(),
            sectUnlocked = false,
            sectLevel = 0,
            sectSkillLevels = Array.Empty<int>(),
            titleUnlocked = false,
            titleLevel = 0,
            titleSkillLevels = Array.Empty<int>(),
            inheritanceUnlocked = false,
            inheritanceLevel = 0,
            inheritanceSkillLevels = Array.Empty<int>(),
            breathQi = 0,
            breathGold = 0,
            breathPower = 0,
            breathTimer = 0,
            breathStoredSeconds = 0,
            legacyQiPct = 0,
            legacyGoldPct = 0,
            legacyPowerPct = 0,
            version = CurrentVersion
        };
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause) SaveNow();
    }

    private void OnApplicationQuit()
    {
        SaveNow();
    }

    private void ApplyMigrations()
    {
        if (Data.version < 2)
        {
            if (Data.sectSkillLevels == null || Data.sectSkillLevels.Length == 0)
            {
                Data.sectSkillLevels = Data.sectLevel > 0 ? new[] { Data.sectLevel } : Array.Empty<int>();
            }
            Data.version = 2;
        }

        if (Data.version < 3)
        {
            if (Data.flameSkillLevels == null)
            {
                Data.flameSkillLevels = Data.flameLevel > 0 ? new[] { Data.flameLevel } : Array.Empty<int>();
            }
            Data.version = 3;
        }

        if (Data.version < 4)
        {
            if (Data.titleSkillLevels == null || Data.titleSkillLevels.Length == 0)
            {
                Data.titleSkillLevels = Data.titleLevel > 0 ? new[] { Data.titleLevel } : Array.Empty<int>();
            }
            Data.version = 4;
        }

        if (Data.version > CurrentVersion)
        {
            Debug.LogWarning($"Save version {Data.version} is newer than expected {CurrentVersion}. Please update the game.");
        }
        if (Data.version < 5)
        {
            if (Data.inheritanceSkillLevels == null || Data.inheritanceSkillLevels.Length == 0)
            {
                Data.inheritanceSkillLevels = Data.inheritanceLevel > 0 ? new[] { Data.inheritanceLevel } : Array.Empty<int>();
            }
            Data.version = 5;
        }
    }
}
