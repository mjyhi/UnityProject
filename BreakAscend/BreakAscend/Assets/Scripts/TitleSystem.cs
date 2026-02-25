// TitleSystem.cs
/// <summary>
/// 头衔系统：沿用 SkillSystemBase 的存档/升级逻辑，读取 GameConfig.titleSkills。
/// 触发解锁条件后即可在 FeatureList 中展示并升级，提升战斗力等收益。
/// </summary>
public class TitleSystem : SkillSystemBase
{
    protected override MartialSkillDefinition[] Definitions => config?.titleSkills;

    protected override bool IsUnlocked => unlocks == null || unlocks.TitleUnlocked;

    protected override int[] ReadSavedLevels(SaveData data) => data.titleSkillLevels;

    protected override void WriteSavedLevels(SaveData data, int[] arr) => data.titleSkillLevels = arr;

    protected override void WriteTotalLevel(SaveData data, int totalLevel) => data.titleLevel = totalLevel;
}
