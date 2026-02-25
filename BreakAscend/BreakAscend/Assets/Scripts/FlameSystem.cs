// FlameSystem.cs
/// <summary>
/// 异火系统：继承 SkillSystemBase，读取 GameConfig.flameSkills 并映射对应的存档字段。
/// </summary>
public class FlameSystem : SkillSystemBase
{
    protected override MartialSkillDefinition[] Definitions => config?.flameSkills;

    protected override bool IsUnlocked => unlocks == null || unlocks.FlameUnlocked;

    protected override int[] ReadSavedLevels(SaveData data) => data.flameSkillLevels;

    protected override void WriteSavedLevels(SaveData data, int[] arr) => data.flameSkillLevels = arr;

    protected override void WriteTotalLevel(SaveData data, int totalLevel) => data.flameLevel = totalLevel;
}
