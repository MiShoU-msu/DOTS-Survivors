using Unity.Entities;

public struct EnemyConfigRef : IBufferElementData
{
    public int id;
}

public struct EnemyAppliedVersion : IComponentData
{
    public int Version;
}

public struct EnemyDatabaseReady : IComponentData
{
    public int Version;
}
