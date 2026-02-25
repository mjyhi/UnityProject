// ISkillSystem.cs
public interface ISkillSystem
{
    bool ContainsSkill(string skillId);
    MartialSkillInfo GetSkillInfo(string skillId);
    bool TryUpgradeSkill(string skillId, Wallet wallet);
}
