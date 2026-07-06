using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using PipelineUtility;
using Unity.Burst;
using UnityEngine;
using UnityEditor;

#region PipelineUtility
namespace PipelineUtility
{
    public static class PipelineRuntimeUtility
    {
        // ============ Hash 工具 ============
        // FNV-1a，patches 必须先排序
        public static int ComputePipelineHash(int basePipelineId, in DynamicBuffer<PipelinePatch> patches)
        {
            uint h = (uint)basePipelineId * 16777619u;
            for (int i = 0; i < patches.Length; i++)
            {
                var p = patches[i];
                uint k = 2166136261u;
                k = (k ^ (uint)p.id) * 16777619u;
                k = (k ^ (uint)p.patchType) * 16777619u;
                k = (k ^ (uint)p.damageType) * 16777619u;
                k = (k ^ math.asuint(p.value)) * 16777619u;
                k = (k ^ (uint)p.priority) * 16777619u;
                h ^= k;
            }
            return (int)h;
        }
        public static BlobAssetReference<DamagePipelineBlob> BuildPipeline(DamageStep[] steps)
        {
            using (var builder = new BlobBuilder(Allocator.Temp))
            {
                ref var root = ref builder.ConstructRoot<DamagePipelineBlob>();
                var arr = builder.Allocate(ref root.steps, steps.Length);

                for (int i = 0; i < steps.Length; i++)
                {
                    arr[i] = steps[i];
                }

                return builder.CreateBlobAssetReference<DamagePipelineBlob>(Allocator.Persistent);
            }
        }
    }
}
#endregion

#region PipelineCacheInitSystem
// ============ Cache 初始化 ============
[BurstCompile]
[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial struct PipelineCacheInitSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        var em = state.EntityManager;
        var e = em.CreateEntity(typeof(PipelineCache));
        em.SetComponentData(e, new PipelineCache
        {
            Map = new NativeHashMap<int, BlobAssetReference<DamagePipelineBlob>>(64, Allocator.Persistent)
        });
        state.Enabled = false;
    }
    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton<PipelineCache>(out var cache))
        {
            foreach (var kv in cache.Map)
                if (kv.Value.IsCreated) kv.Value.Dispose();
            cache.Map.Dispose();
        }
    }
}
#endregion

#region PatchDirtySystem
[BurstCompile]
public partial struct PatchDirtyJob : IJobEntity
{
    [BurstCompile]
    void Execute(ref AttackerPipelineState state, in BasePipelineRef baseRef, in DynamicBuffer<PipelinePatch> patches)
    {
        int hash = PipelineRuntimeUtility.ComputePipelineHash(baseRef.pipelineId, patches);
        state.CurrentHash = hash;
    }
}
[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateBefore(typeof(PipelineBuildSystem))]
public partial struct PatchDirtySystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        state.Dependency = new PatchDirtyJob().ScheduleParallel(state.Dependency);
    }
}
#endregion

#region PipelineBuildSystem
[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(PatchDirtySystem))]
public partial struct PipelineBuildSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PipelineCache>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var cache = SystemAPI.GetSingletonRW<PipelineCache>();
        var map = cache.ValueRW.Map;

        foreach (var (pipelineState, baseRef, patches) in SystemAPI.Query<RefRW<AttackerPipelineState>, BasePipelineRef, DynamicBuffer<PipelinePatch>>())
        {
            var currentHash = pipelineState.ValueRO.CurrentHash;
            var builtHash = pipelineState.ValueRO.BuiltHash;
            if (currentHash == builtHash && map.ContainsKey(currentHash))
            {
                continue;
            }
            if (!map.ContainsKey(currentHash))
            {
                var blob = BuildPipeline(ref baseRef.Value.Value, patches);
                map.Add(currentHash, blob);
            }
            pipelineState.ValueRW.BuiltHash = currentHash;
        }
    }
    private BlobAssetReference<DamagePipelineBlob> BuildPipeline(ref DamagePipelineBlob baseBlob, in DynamicBuffer<PipelinePatch> patches)
    {
        // ---- 1. 用 dict 合并 base + patches ----
        var dict = new Dictionary<int, DamageStep>(baseBlob.steps.Length + patches.Length);
        for (int i = 0; i < baseBlob.steps.Length; i++)
        {
            var s = baseBlob.steps[i];
            dict[s.id] = s;
        }

        for (int i = 0; i < patches.Length; i++)
        {
            var p = patches[i];
            switch (p.patchType)
            {
                case PipelinePatchType.AddStep:
                    dict[p.id] = new DamageStep { id = p.id, type = p.damageType, value = p.value, priority = p.priority };
                    break;
                case PipelinePatchType.RemoveStep:
                    dict.Remove(p.id);
                    break;
                case PipelinePatchType.ModifyStep:
                    if (dict.TryGetValue(p.id, out var s))
                    {
                        s.type = p.damageType;
                        s.value = p.value;
                        s.priority = p.priority;
                        dict[p.id] = s;
                    }
                    break;
            }
        }

        // ---- 2. 排序 ----
        var list = new List<DamageStep>(dict.Values);
        list.Sort((a, b) =>
        {
            int c = a.priority.CompareTo(b.priority);
            return c != 0 ? c : a.id.CompareTo(b.id);
        });

        // ---- 3. BlobBuilder 构建 ----
        using (var builder = new BlobBuilder(Allocator.Temp))
        {
            ref var root = ref builder.ConstructRoot<DamagePipelineBlob>();
            var arr = builder.Allocate(ref root.steps, list.Count);
            for (int i = 0; i < list.Count; i++) arr[i] = list[i];
            return builder.CreateBlobAssetReference<DamagePipelineBlob>(Allocator.Persistent);
        }
    }
}
#endregion
//[UpdateBefore(typeof(DamageExecuteSystem))]
//public partial class TestSystem : SystemBase
//{
//    protected override void OnUpdate()
//    {
//        Entities.ForEach((ref DynamicBuffer<PipelinePatch> patchs, in PlasmaBlastData data) =>
//        {
//            if (patchs.Length > 0) return;
//            patchs.Add(new PipelinePatch
//            {
//                pipelineId = 1,
//                id = 4,
//                patchType = PipelinePatchType.AddStep,
//                damageType = DamageStepType.Multiply,
//                value = 3f,
//                priority = 999
//            });

//        }).WithoutBurst()
//        .Run();
//    }
//}