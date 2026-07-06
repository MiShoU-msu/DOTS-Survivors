using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct EnemySpawnJob : IJobEntity
{
    public double elapsedTime;
    public float3 playerPosition;
    public EntityCommandBuffer.ParallelWriter ecb;
    void Execute([ChunkIndexInQuery] int chunkIndex, DynamicBuffer<EnemyData> enemies)
    {
        for(int i = 0;i<enemies.Length;i++)
        {
            var enemy = enemies[i];

            if (elapsedTime < enemy.nextReadyTime) continue;

            enemy.nextReadyTime = elapsedTime + enemy.spawnInterval;

            for(int spawnIndex = 0;spawnIndex<enemy.spawnCount;spawnIndex++)
            {
                SpawnEnemy(chunkIndex, ref enemy);
            }

            enemies[i] = enemy;
        }
    }
    private void SpawnEnemy(int chunkIndex,ref EnemyData enemy)
    {
        var spawnAngle = enemy.random.NextFloat(0, math.TAU);
        var spawnPoint = new float3
        {
            x = math.cos(spawnAngle),
            y = math.sin(spawnAngle),
            z = 0f
        };
        spawnPoint *= enemy.spawnDistance;
        spawnPoint += playerPosition;

        var newEnemy = ecb.Instantiate(chunkIndex, enemy.EnemyPrefab);
        ecb.SetComponent(chunkIndex, newEnemy, LocalTransform.FromPositionRotation(spawnPoint, quaternion.identity));

        var categoryBuffer = ecb.SetBuffer<EnemyCategoryRef>(chunkIndex, newEnemy);
        for(int i = 0;i<enemy.categories.Length;i++)
        {
            categoryBuffer.Add(new EnemyCategoryRef
            {
                Value = enemy.categories[i]
            });
        }
    }
}

[BurstCompile]
public partial struct EnemySpawnSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
        state.RequireForUpdate<PlayerTag>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elapsedTime = SystemAPI.Time.ElapsedTime;

        var ecb = SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        var playerEntity = SystemAPI.GetSingletonEntity<PlayerTag>();
        var playerPosition = SystemAPI.GetComponent<LocalTransform>(playerEntity).Position;

        state.Dependency = new EnemySpawnJob
        {
            elapsedTime = elapsedTime,
            playerPosition = playerPosition,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
