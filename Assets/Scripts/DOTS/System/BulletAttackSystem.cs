using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using Unity.Burst;
using Unity.Entities;
using Unity.Physics;
using Unity.Physics.Systems;
using Unity.Transforms;
using UnityEngine;
using Unity.Collections;

[BurstCompile]
public struct BulletAttackJob : ITriggerEventsJob
{
    [ReadOnly] public ComponentLookup<BulletTag> BulletLookUp;
    [ReadOnly] public ComponentLookup<EnemyTag> EnemyLookUp;
    [ReadOnly] public ComponentLookup<AttributeVector> AttributeVectorLookUp;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookUp;
    public BufferLookup<DamageRequest> DamageLookUp;
    public BufferLookup<OnHitTriggerEvent> OnHitLookUp;

    public EntityCommandBuffer.ParallelWriter ecb;

    public void Execute(TriggerEvent triggerEvent)
    {
        Entity Bullet;
        Entity EnemyEntity;

        if (BulletLookUp.HasComponent(triggerEvent.EntityA) && EnemyLookUp.HasComponent(triggerEvent.EntityB))
        {
            Bullet = triggerEvent.EntityA;
            EnemyEntity = triggerEvent.EntityB;
        }
        else if (BulletLookUp.HasComponent(triggerEvent.EntityB) && EnemyLookUp.HasComponent(triggerEvent.EntityA))
        {
            Bullet = triggerEvent.EntityB;
            EnemyEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var bulletTag = BulletLookUp[Bullet];
        var attacker = bulletTag.weapon;

        if (attacker == Entity.Null) return;

        if (!AttributeVectorLookUp.TryGetComponent(attacker, out var vec)) return;

        var baseDamage = vec.Current[(int)AttributeType.Attack];

        if (!DamageLookUp.HasBuffer(attacker)) return;

        var req = DamageLookUp[attacker];
        req.Add(new DamageRequest
        {
            Attacker = attacker,
            Target = EnemyEntity,
            baseDamage = baseDamage,
            PipelineOwner = attacker,
            damageType = bulletTag.damageType
        });
        DestroyEntityLookUp.SetComponentEnabled(Bullet, true);

        if (OnHitLookUp.HasBuffer(attacker))
        {
            ecb.AppendToBuffer(0, attacker, new OnHitTriggerEvent
            {
                Target = EnemyEntity,
                Damage = baseDamage,
                RandomSeed = 1
            });

            var player = bulletTag.owner;
            if (OnHitLookUp.HasBuffer(player))
            {
                ecb.AppendToBuffer(0, player, new OnHitTriggerEvent
                {
                    Target = EnemyEntity,
                    Damage = baseDamage,
                    RandomSeed = 1
                });
            }
        }
    }
}

[BurstCompile]
[UpdateInGroup(typeof(PhysicsSystemGroup))]
[UpdateAfter(typeof(PhysicsSimulationGroup))]
[UpdateBefore(typeof(AfterPhysicsSystemGroup))]
public partial struct BulletAttackSystem : ISystem
{
    private ComponentLookup<BulletTag> _bulletLookup;
    private ComponentLookup<EnemyTag> _enemyLookup;
    private ComponentLookup<AttributeVector> _attributeLookup;
    private ComponentLookup<DestroyEntityFlag> _destroyEntityLookup;
    private BufferLookup<DamageRequest> _damageLookup;
    private BufferLookup<OnHitTriggerEvent> _onHitLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _bulletLookup = SystemAPI.GetComponentLookup<BulletTag>(true);
        _enemyLookup = SystemAPI.GetComponentLookup<EnemyTag>(true);
        _attributeLookup = SystemAPI.GetComponentLookup<AttributeVector>(true);
        _destroyEntityLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>();
        _damageLookup = SystemAPI.GetBufferLookup<DamageRequest>();
        _onHitLookup = SystemAPI.GetBufferLookup<OnHitTriggerEvent>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _bulletLookup.Update(ref state);
        _enemyLookup.Update(ref state);
        _attributeLookup.Update(ref state);
        _destroyEntityLookup.Update(ref state);
        _damageLookup.Update(ref state);
        _onHitLookup.Update(ref state);

        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new BulletAttackJob
        {
            BulletLookUp = _bulletLookup,
            EnemyLookUp = _enemyLookup,
            AttributeVectorLookUp = _attributeLookup,
            DamageLookUp = _damageLookup,
            DestroyEntityLookUp = _destroyEntityLookup,
            OnHitLookUp = _onHitLookup,
            ecb = ecb
        }.Schedule(simulationSingleton, state.Dependency);
    }
}
