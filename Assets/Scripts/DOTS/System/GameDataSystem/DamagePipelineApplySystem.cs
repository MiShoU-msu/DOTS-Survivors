using Unity.Burst;
using Unity.Entities;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
[UpdateBefore(typeof(PipelineCacheInitSystem))]
[UpdateAfter(typeof(WeaponApplySystem))]
public partial class DamagePipelineApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<DamagePipelineDatabaseReady>();
    }
    protected override void OnUpdate()
    {
        if (!DamagePipelineRuntimeStore.IsReady) return;

        int version = DamagePipelineRuntimeStore.Version;
        var em = EntityManager;

        Entities
            .ForEach((Entity entity, in DamagePipelineConfigRef config) =>
            {
                if (em.HasComponent<DamagePipelineAppliedVersion>(entity))
                {
                    var applied = em.GetComponentData<DamagePipelineAppliedVersion>(entity);
                    if (applied.Version == version)
                    {
                        return;
                    }
                }

                if (!DamagePipelineRuntimeStore.TryGetBlob(config.pipelineId, out var blob))
                {
                    Debug.LogError($"DamagePipeline not found. PipelineId: {config.pipelineId}, Entity: {entity}");
                    return;
                }

                if (em.HasComponent<BasePipelineRef>(entity))
                {
                    em.SetComponentData(entity, new BasePipelineRef
                    {
                        pipelineId = config.pipelineId,
                        Value = blob
                    });
                }
                else
                {
                    em.AddComponentData(entity, new BasePipelineRef
                    {
                        pipelineId = config.pipelineId,
                        Value = blob
                    });
                }

                if (!em.HasComponent<AttackerPipelineState>(entity))
                {
                    em.AddComponentData(entity, new AttackerPipelineState());
                }

                if (!em.HasBuffer<PipelinePatch>(entity))
                {
                    em.AddBuffer<PipelinePatch>(entity);
                }

                if (!em.HasBuffer<DamageRequest>(entity))
                {
                    em.AddBuffer<DamageRequest>(entity);
                }

                if (em.HasComponent<DamagePipelineAppliedVersion>(entity))
                {
                    em.SetComponentData<DamagePipelineAppliedVersion>(entity, new DamagePipelineAppliedVersion
                    {
                        Version = version
                    });
                }
                else
                {
                    em.AddComponentData<DamagePipelineAppliedVersion>(entity, new DamagePipelineAppliedVersion
                    {
                        Version = version
                    });
                }
            })
            .WithoutBurst()
            .WithStructuralChanges()
            .Run();
    }
}
