using Unity.Burst;
using Unity.Entities;

[BurstCompile]
public partial struct BulletExpireTimeJob : IJobEntity
{
    public double elapsedTime;
    public EntityCommandBuffer.ParallelWriter ecb;
    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex,Entity entity,in BulletExpireTime time)
    {
        if (time.Value > elapsedTime) return;

        ecb.SetComponentEnabled<DestroyEntityFlag>(chunkIndex, entity, true);
    }
}

[BurstCompile]
[UpdateAfter(typeof(DamageExecuteSystem))]
partial struct BulletExpireTimeSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elapsedTime = SystemAPI.Time.ElapsedTime;
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new BulletExpireTimeJob
        {
            elapsedTime = elapsedTime,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
