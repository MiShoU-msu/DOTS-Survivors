using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct PlayerAttackJob : IJobEntity
{
    public double elapsedTime;
    [ReadOnly] public PhysicsWorld physicsWorld;
    public EntityCommandBuffer.ParallelWriter ecb;
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity player, DynamicBuffer<WeaponData> weapons, in LocalTransform transform)
    {
        var spawnPosition = transform.Position;

        for (int i = 0; i < weapons.Length; i++)
        {
            var weapon = weapons[i];

            if (weapon.nextReadyTime > elapsedTime) continue;

            if (!TryGetClosestEnemy(spawnPosition, weapon, out var closestEnemyPosition)) continue;

            switch (weapon.partten)
            {
                case WeaponAttackPartten.CircleBurst:
                    SpawnCircle(chunkIndex, player, spawnPosition, weapon);
                    break;
                case WeaponAttackPartten.AimCloestEnemy:
                    SpawnTowardClosestEnemy(chunkIndex, player, spawnPosition, closestEnemyPosition, weapon);
                    break;
                default:
                    break;
            }

            weapon.nextReadyTime = elapsedTime + weapon.cd;
            weapons[i] = weapon;
        }
    }
    private bool TryGetClosestEnemy(float3 spawnPosition, WeaponData weapon, out float3 closestEnemyPosition)
    {
        closestEnemyPosition = float3.zero;

        var aabbInput = new OverlapAabbInput
        {
            Aabb = new Aabb
            {
                Min = spawnPosition - weapon.DetectionSize,
                Max = spawnPosition + weapon.DetectionSize
            },
            Filter = weapon.collisionFilter
        };

        var overlapHits = new NativeList<int>(Allocator.Temp);

        if (physicsWorld.OverlapAabb(aabbInput, ref overlapHits))
        {
            var minDistanceSq = float.MaxValue;

            foreach (var overlapHit in overlapHits)
            {
                var curEnemyPosition = physicsWorld.Bodies[overlapHit].WorldFromBody.pos;
                var distanceToPlayerSq = math.distancesq(spawnPosition.xy, curEnemyPosition.xy);

                if (distanceToPlayerSq < minDistanceSq)
                {
                    minDistanceSq = distanceToPlayerSq;
                    closestEnemyPosition = curEnemyPosition;
                }
            }

            overlapHits.Dispose();
            return true;
        }
        else
        {
            overlapHits.Dispose();
            return false;
        }
    }

    private void SpawnTowardClosestEnemy(int chunkIndex, Entity player, float3 spawnPosition, float3 enemyPosition, WeaponData weapon)
    {
        var count = weapon.projectileCount;
        var vectorToClosestEnemy = enemyPosition - spawnPosition;
        var angleToClosestEnemy = math.atan2(vectorToClosestEnemy.y, vectorToClosestEnemy.x);
        var spreadRadians = math.radians(weapon.spreadAngle);

        for (int i = 0; i < count; i++)
        {
            var offset = count == 1 ? 0f : spreadRadians * (i - (count - 1) * 0.5f) / (count - 1);
            SpawnProjectile(chunkIndex, player, spawnPosition, angleToClosestEnemy + offset, weapon);
        }
    }
    private void SpawnCircle(int chunkIndex, Entity player, float3 spawnPosition, WeaponData weapon)
    {
        var count = weapon.projectileCount;

        for (int i = 0; i < count; i++)
        {
            var angle = math.TAU * i / count;
            SpawnProjectile(chunkIndex, player, spawnPosition, angle, weapon);
        }
    }
    private void SpawnProjectile(int chunkIndex, Entity player, float3 spawnPosition, float angle, WeaponData weapon)
    {
        var spawnOrientation = quaternion.Euler(0f, 0f, angle);
        var attack = ecb.Instantiate(chunkIndex, weapon.AttackPrefab);

        ecb.SetComponent(chunkIndex, attack, LocalTransform.FromPositionRotation(spawnPosition, spawnOrientation));
        ecb.SetComponent(chunkIndex, attack, new BulletTag
        {
            owner = player,
            weapon = weapon.WeaponEntity,
            damageType = weapon.damageType
        });
        ecb.SetComponent(chunkIndex, attack, new BulletExpireTime
        {
            Value = elapsedTime + weapon.expireTime
        });
    }
}

[BurstCompile]
public partial struct PlayerAttackSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BeginInitializationEntityCommandBufferSystem.Singleton>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var elapsedTime = SystemAPI.Time.ElapsedTime;

        var physicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().PhysicsWorld;

        var ecb = SystemAPI.GetSingleton<BeginInitializationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new PlayerAttackJob
        {
            elapsedTime = elapsedTime,
            physicsWorld = physicsWorld,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
