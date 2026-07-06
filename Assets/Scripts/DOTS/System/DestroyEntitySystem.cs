using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct DestroyEntityJob : IJobEntity
{
    public EntityCommandBuffer.ParallelWriter ecb;
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity entity, in DestroyEntityFlag destroyFlag)
    {
        ecb.DestroyEntity(chunkIndex, entity);
    }
}
[BurstCompile]
public partial struct DestroyEntityWithGemJob : IJobEntity
{
    public EntityCommandBuffer.ParallelWriter ecb;
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity entity, in GemPrefab gemPrefab, in LocalToWorld transform, in DestroyEntityFlag destroyFlag)
    {
        var newGem = ecb.Instantiate(chunkIndex, gemPrefab.Value);
        ecb.SetComponent(chunkIndex, newGem, LocalTransform.FromPosition(transform.Position));

        ecb.DestroyEntity(chunkIndex, entity);
    }
}

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup),OrderLast = true)]
[UpdateBefore(typeof(EndSimulationEntityCommandBufferSystem))]
public partial struct DestroyEntitySystem : ISystem
{
    private Entity playerDestroyedSignalEntity;
    private EntityQuery entityDestroyQuery;
    private EntityQuery gemDestroyQuery;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
        //state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();

        entityDestroyQuery = SystemAPI.QueryBuilder()
            .WithAll<DestroyEntityFlag>()
            .WithNone<PlayerTag, GemPrefab>()
            .Build();

        gemDestroyQuery = SystemAPI.QueryBuilder()
            .WithAll<DestroyEntityFlag, GemPrefab, LocalToWorld>()
            .WithNone<PlayerTag>()
            .Build();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new DestroyEntityJob
        {
            ecb = ecb
        }.ScheduleParallel(entityDestroyQuery, state.Dependency);

        state.Dependency = new DestroyEntityWithGemJob
        {
            ecb = ecb
        }.ScheduleParallel(gemDestroyQuery, state.Dependency);
    }
}
