using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
[UpdateAfter(typeof(DamagePipelineApplySystem))]
[UpdateBefore(typeof(PipelineCacheInitSystem))]
public partial class DamagePipelinePatchApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<DamagePipelinePatchDatabaseReady>();
    }
    protected override void OnUpdate()
    {
        if (!DamagePipelinePatchRuntimeStore.IsReady) return;

        int version = DamagePipelinePatchRuntimeStore.Version;
        var em = EntityManager;

        Entities
            .ForEach((Entity entity, DynamicBuffer<DamagePipelinePatchConfigRef> patchRef) =>
            {
                if (em.HasComponent<DamagePipelinePatchAppliedVersion>(entity))
                {
                    var applied = em.GetComponentData<DamagePipelinePatchAppliedVersion>(entity);
                    if (applied.Version == version) return;
                }

                if (!em.HasBuffer<PipelinePatch>(entity))
                {
                    em.AddBuffer<PipelinePatch>(entity);
                }

                var runtimePatches = em.GetBuffer<PipelinePatch>(entity);

                RemoveConfigPatches(runtimePatches);

                for(int i=0;i<patchRef.Length;i++)
                {
                    int patchId = patchRef[i].patchId;

                    if (!DamagePipelinePatchRuntimeStore.TryBuildPatch(patchId, out var patch))
                    {
                        Debug.LogError($"PipelinePatch not found. patchId: {patchId}, Entity: {entity}");
                        continue;
                    }

                    runtimePatches.Add(patch);
                }

                if (em.HasChunkComponent<DamagePipelinePatchAppliedVersion>(entity))
                {
                    em.SetComponentData(entity, new DamagePipelinePatchAppliedVersion
                    {
                        Version = version
                    });
                }
                else
                {
                    em.AddComponentData(entity, new DamagePipelinePatchAppliedVersion
                    {
                        Version = version
                    });
                }
            })
            .WithoutBurst()
            .WithStructuralChanges()
            .Run();
    }
    private void RemoveConfigPatches(DynamicBuffer<PipelinePatch> patches)
    {
        var configSource = new FixedString32Bytes("Config");

        for(int i = patches.Length - 1; i >= 0; i--)
        {
            if (patches[i].source.Equals(configSource))
            {
                patches.RemoveAt(i);
            }
        }
    }
}
