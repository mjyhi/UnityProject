// IProgressionProvider.cs
/// <summary>
/// 提供 FeatureList 等 UI 所需的只读境界信息，方便在编辑器中使用临时数据。
/// </summary>
public interface IProgressionProvider
{
    int StageIndex { get; }
    int SubLevel { get; }
    RealmDefinition CurrentRealm { get; }
    bool HasReached(int targetStageIndex, int targetSubLevel);
}
