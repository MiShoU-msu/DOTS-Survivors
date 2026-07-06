using Unity.Entities;

public struct DamagePipelinePatchConfigRef : IBufferElementData
{
    public int patchId;
}
public struct DamagePipelinePatchAppliedVersion : IComponentData
{
    public int Version;
}
public struct DamagePipelinePatchDatabaseReady : IComponentData
{
    public int Version;
}