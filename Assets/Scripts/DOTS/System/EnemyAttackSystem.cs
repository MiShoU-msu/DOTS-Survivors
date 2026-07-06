using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Physics.Systems;
using UnityEngine;
using UnityEngine.LowLevel;

[BurstCompile]
public struct EnemyAttackJob : ICollisionEventsJob
{
    [ReadOnly] public ComponentLookup<PlayerTag> PlayerLookUp;
    [ReadOnly] public ComponentLookup<EnemyTag> EnemyLookUp;
    [ReadOnly] public ComponentLookup<AttributeVector> AttributeVectorLookUp;

    public ComponentLookup<EnemyCooldownExpirationTimestamp> CooldownLookUp;
    public BufferLookup<DamageRequest> DamageLookUp;
    public BufferLookup<OnHitTriggerEvent> OnHitLookUp;

    public EntityCommandBuffer.ParallelWriter ecb;

    public double ElapsedTime;
    public void Execute(CollisionEvent collisionEvent)
    {
        Entity player;
        Entity enemy;
        if (PlayerLookUp.HasComponent(collisionEvent.EntityA) && EnemyLookUp.HasComponent(collisionEvent.EntityB))
        {
            player = collisionEvent.EntityA;
            enemy = collisionEvent.EntityB;
        }
        else if (PlayerLookUp.HasComponent(collisionEvent.EntityB) && EnemyLookUp.HasComponent(collisionEvent.EntityA))
        {
            player = collisionEvent.EntityB;
            enemy = collisionEvent.EntityA;
        }
        else
        {
            return;
        }

        if (CooldownLookUp.IsComponentEnabled(enemy)) return;

        var vec = AttributeVectorLookUp[enemy];
        CooldownLookUp[enemy] = new EnemyCooldownExpirationTimestamp
        {
            Value = vec.Current[(int)AttributeType.CD] + ElapsedTime
        };
        CooldownLookUp.SetComponentEnabled(enemy, true);

        var baseDamage = vec.Current[(int)AttributeType.Attack];

        var req = DamageLookUp[enemy];
        req.Add(new DamageRequest
        {
            Attacker = enemy,
            Target = player,
            baseDamage = baseDamage,
            PipelineOwner = enemy,
            damageType = EnemyLookUp[enemy].damageType
        });

        if (OnHitLookUp.HasBuffer(enemy))
        {
            ecb.AppendToBuffer(0, enemy, new OnHitTriggerEvent
            {
                Target = player,
                Damage = baseDamage,
                RandomSeed = 1
            });
        }
    }
}

[BurstCompile]
[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
[UpdateBefore(typeof(AfterPhysicsSystemGroup))]
public partial struct EnemyAttackSystem : ISystem
{
    private ComponentLookup<PlayerTag> _playerLookup;
    private ComponentLookup<EnemyTag> _enemyLookup;
    private ComponentLookup<AttributeVector> _attributeLookup;
    private ComponentLookup<EnemyCooldownExpirationTimestamp> _enemyCooldownExpirationTimestamp;
    private BufferLookup<DamageRequest> _damageLookup;
    private BufferLookup<OnHitTriggerEvent> _onHitLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _playerLookup = SystemAPI.GetComponentLookup<PlayerTag>(true);
        _enemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true);
        _attributeLookup = SystemAPI.GetComponentLookup<AttributeVector>(true);
        _enemyCooldownExpirationTimestamp = SystemAPI.GetComponentLookup<EnemyCooldownExpirationTimestamp>();
        _damageLookup = SystemAPI.GetBufferLookup<DamageRequest>();
        _onHitLookup = SystemAPI.GetBufferLookup<OnHitTriggerEvent>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _playerLookup.Update(ref state);
        _enemyLookup.Update(ref state);
        _attributeLookup.Update(ref state);
        _enemyCooldownExpirationTimestamp.Update(ref state);
        _damageLookup.Update(ref state);
        _onHitLookup.Update(ref state);

        var elapsedTime = SystemAPI.Time.ElapsedTime;
        foreach (var (vec, cooldownEnabled, cooldown) in SystemAPI.Query<AttributeVector, EnabledRefRW<EnemyCooldownExpirationTimestamp>, EnemyCooldownExpirationTimestamp>())
        {
            if (cooldown.Value > elapsedTime) continue;
            cooldownEnabled.ValueRW = false;
        }

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = new EnemyAttackJob
        {
            PlayerLookUp = _playerLookup,
            EnemyLookUp = _enemyLookup,
            AttributeVectorLookUp = _attributeLookup,
            CooldownLookUp = _enemyCooldownExpirationTimestamp,
            DamageLookUp = _damageLookup,
            OnHitLookUp = _onHitLookup,
            ElapsedTime = elapsedTime,
            ecb = ecb
        }.Schedule(simulationSingleton, state.Dependency);
    }
}
