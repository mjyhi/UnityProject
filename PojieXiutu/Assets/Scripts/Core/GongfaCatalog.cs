using UnityEngine;

public static class GongfaCatalog
{
    public static readonly GongfaDefinition[] Definitions =
    {
        Create("qingyuan", "青元功", "以最基础的吐纳为纲，凝练灵气反复压缩成青元之炁，稳固根基，适合长期打磨。", 1,
            new float[] { 8f, 12f, 16f, 22f, 28f, 36f, 44f, 52f, 64f, 80f }, "吸纳"),
        Create("guben", "固本培元诀", "调息经络，稳固丹田结构，缓缓积累元气厚度，使根骨不散、灵力不虚。", 2,
            new float[] { 10f, 15f, 22f, 30f, 40f, 52f, 66f, 82f, 100f, 120f }, "吸纳"),
        Create("danxia", "丹霞凝元经", "以丹霞之意炼化内息，凝聚成珠，提升灵力密度与运转效率，为结丹铺路。", 3,
            new float[] { 12f, 18f, 26f, 36f, 48f, 62f, 78f, 96f, 118f, 140f }, "吸纳"),
        Create("xuantie", "玄胎养神法", "温养元婴形神，稳其神识海，令灵力与神识相互滋养，提升续航与稳定。", 4,
            new float[] { 14f, 21f, 30f, 42f, 56f, 72f, 90f, 110f, 132f, 160f }, "吸纳"),
        Create("taixu", "太虚炼魂篇", "以虚为炉、以神为火，炼魂塑神，强化神魂承载力，减少走火入魔风险。", 5,
            new float[] { 16f, 24f, 34f, 48f, 64f, 82f, 102f, 124f, 148f, 180f }, "吸纳"),
        Create("xinghe", "星河运转诀", "引星河之势贯通经脉，打通虚实之门，使灵力运转更顺畅，破虚见真。", 6,
            new float[] { 18f, 27f, 38f, 54f, 72f, 92f, 114f, 138f, 164f, 200f }, "吸纳"),
        Create("guiyi", "归一合道录", "合天地之力与自身之道，调和五行，令气机合一，提升整体灵力上限。", 7,
            new float[] { 20f, 30f, 42f, 60f, 80f, 102f, 126f, 152f, 180f, 210f }, "吸纳"),
        Create("qiankun", "乾坤化界法", "以乾坤为镜，淬炼体魄与灵识，压缩灵力为界，增强对大道的承载能力。", 8,
            new float[] { 22f, 33f, 46f, 66f, 88f, 112f, 138f, 166f, 196f, 220f }, "吸纳"),
        Create("tianyuan", "天渊渡劫篇", "观天意、明劫数，稳心守神，以雷劫淬体炼魂，降低渡劫失败概率。", 9,
            new float[] { 24f, 36f, 50f, 72f, 96f, 122f, 150f, 180f, 210f, 230f }, "吸纳"),
        Create("feisheng", "飞升问道经", "以大道为师，贯通诸法归一，凝练道心，助力最终飞升与境界升华。", 10,
            new float[] { 26f, 39f, 54f, 78f, 104f, 132f, 162f, 194f, 218f, 240f }, "吸纳"),
    };

    public static int Count => Definitions.Length;

    public static GongfaDefinition Get(int index)
    {
        if (index < 0 || index >= Definitions.Length)
        {
            return Definitions[0];
        }

        return Definitions[index];
    }

    private static GongfaDefinition Create(string id, string name, string description, int unlockStage, float[] bonusByLevel, string effectLabel)
    {
        var baseQi = 10f + (unlockStage - 1) * 20f;
        var baseStone = 20f + (unlockStage - 1) * 40f;
        return new GongfaDefinition(id, name, description, unlockStage, baseQi, baseStone, bonusByLevel, effectLabel);
    }
}

public sealed class GongfaDefinition
{
    public GongfaDefinition(string id, string name, string description, int unlockStage, float baseQi, float baseStone, float[] bonusByLevel, string effectLabel)
    {
        Id = id;
        Name = name;
        Description = description;
        UnlockStage = unlockStage;
        BaseQi = baseQi;
        BaseStone = baseStone;
        BonusByLevel = bonusByLevel ?? new float[0];
        EffectLabel = string.IsNullOrWhiteSpace(effectLabel) ? "吸纳" : effectLabel;
    }

    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public int UnlockStage { get; }
    public float BaseQi { get; }
    public float BaseStone { get; }
    public float[] BonusByLevel { get; }
    public string EffectLabel { get; }

    public float GetBonusPercent(int level)
    {
        if (BonusByLevel == null || BonusByLevel.Length == 0)
        {
            return 0f;
        }

        if (level <= 0)
        {
            return 0f;
        }

        var index = Mathf.Clamp(level - 1, 0, BonusByLevel.Length - 1);
        return BonusByLevel[index];
    }
}
