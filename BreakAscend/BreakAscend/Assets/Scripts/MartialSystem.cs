// MartialSystem.cs
/// <summary>
/// 武学系统：SkillSystemBase 的具体实现，负责读取 GameConfig.martialSkills 与对应存档字段。
/// </summary>
public class MartialSystem : SkillSystemBase
{
    protected override MartialSkillDefinition[] Definitions => config?.martialSkills;

    protected override bool IsUnlocked => unlocks == null || unlocks.MartialUnlocked;

    protected override int[] ReadSavedLevels(SaveData data) => data.martialSkillLevels;

    protected override void WriteSavedLevels(SaveData data, int[] arr) => data.martialSkillLevels = arr;

    protected override void WriteTotalLevel(SaveData data, int totalLevel) => data.martialLevel = totalLevel;
}
