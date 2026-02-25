// InheritanceSystem.cs
/// <summary>
/// 传承系统（血脉/衣钵等），继承通用 SkillSystemBase，与其它纵向系统一致。
/// </summary>
public class InheritanceSystem : SkillSystemBase
{
    protected override MartialSkillDefinition[] Definitions => config?.inheritanceSkills;

    protected override bool IsUnlocked => unlocks == null || unlocks.InheritanceUnlocked;

    protected override int[] ReadSavedLevels(SaveData data) => data.inheritanceSkillLevels;

    protected override void WriteSavedLevels(SaveData data, int[] arr) => data.inheritanceSkillLevels = arr;

    protected override void WriteTotalLevel(SaveData data, int totalLevel) => data.inheritanceLevel = totalLevel;
}
