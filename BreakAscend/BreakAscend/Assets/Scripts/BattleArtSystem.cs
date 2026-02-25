// BattleArtSystem.cs
/// <summary>
/// 斗技系统对 SkillSystemBase 的具体实现，直接引用 GameConfig.battleArtSkills 并映射存档字段。
/// </summary>
public class BattleArtSystem : SkillSystemBase
{
    protected override MartialSkillDefinition[] Definitions => config?.battleArtSkills;

    protected override bool IsUnlocked => unlocks == null || unlocks.BattleArtUnlocked;

    protected override int[] ReadSavedLevels(SaveData data) => data.battleArtSkillLevels;

    protected override void WriteSavedLevels(SaveData data, int[] arr) => data.battleArtSkillLevels = arr;

    protected override void WriteTotalLevel(SaveData data, int totalLevel) => data.battleArtLevel = totalLevel;
}
