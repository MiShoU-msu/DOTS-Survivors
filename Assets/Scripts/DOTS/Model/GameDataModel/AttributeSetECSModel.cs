using Unity.Entities;

public struct AttributeSetRef : IComponentData
{
    public int id;
}

public struct AttributeSetAppliedVersion : IComponentData
{
    public int Version;
}

public struct AttributeSetDatabaseReady : IComponentData
{
    public int Version;
}
