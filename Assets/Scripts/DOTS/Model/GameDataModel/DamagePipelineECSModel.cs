using Unity.Entities;

public struct DamagePipelineConfigRef : IComponentData
{
    public int pipelineId;
}

public struct DamagePipelineAppliedVersion : IComponentData
{
    public int Version;
}

public struct DamagePipelineDatabaseReady : IComponentData
{
    public int Version;
}