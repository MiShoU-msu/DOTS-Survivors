using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using Random = Unity.Mathematics.Random;

#region DamageExecuteSystem
[BurstCompile]
public partial struct DamageExecuteJob : IJobEntity
{
    [ReadOnly] public ComponentLookup<AttackerPipelineState> StateLookup;
    [ReadOnly] public NativeHashMap<int, BlobAssetReference<DamagePipelineBlob>> cache;
    [ReadOnly] public ComponentLookup<AttributeVector> AttributeVectorLookUp;
    [ReadOnly] public ComponentLookup<BulletTag> BulletLookUp;
    [ReadOnly] public ComponentLookup<EnemyTag> EnemyLookUp;
    [ReadOnly] public BufferLookup<OnDamagedTriggerEvent> OnDamagedLookup;
    public Entity player;
    public EntityCommandBuffer.ParallelWriter ecb;
    public uint seed;
    [BurstCompile]
    public void Execute([ChunkIndexInQuery] int sortKey, [EntityIndexInQuery] int entityIndex, Entity reqEntity, ref DynamicBuffer<DamageRequest> reqs)
    {
        if (reqs.Length == 0)
        {
            return;
        }

        var rng = Random.CreateFromIndex((uint)entityIndex * 9176u ^ seed);

        for (int i = reqs.Length - 1; i >= 0; i--)
        {
            var req = reqs[i];

            var damageType = req.damageType == DamageType.None ? DamageType.AllDamage : req.damageType;

            var pipelineOwner = req.PipelineOwner != Entity.Null ? req.PipelineOwner : req.Attacker;

            float damage = req.baseDamage;
            bool isCrit = false;
            bool isBlocked = false;

            bool hasPipeline = false;
            BlobAssetReference<DamagePipelineBlob> blobRef = default;

            if (pipelineOwner != Entity.Null && StateLookup.TryGetComponent(pipelineOwner, out var pipeState))
            {
                if (!cache.TryGetValue(pipeState.BuiltHash, out blobRef) || !blobRef.IsCreated)
                {
                    continue;
                }

                hasPipeline = true;
            }

            if (hasPipeline)
            {
                ExecutePipeline(ref blobRef.Value, req, damageType, ref damage, ref isCrit, ref isBlocked, ref rng);
            }

            ecb.AppendToBuffer(sortKey, req.Target, new DamageApplied
            {
                Attacker = req.Attacker,
                Target = req.Target,
                finalDamage = damage,
                isBlocked = isBlocked,
                isCrit = isCrit,
                damageType = damageType
            });

            if ((damageType & DamageType.Heal) == 0 && req.Attacker != Entity.Null && OnDamagedLookup.HasBuffer(req.Attacker))
            {
                ecb.AppendToBuffer(sortKey, req.Attacker, new OnDamagedTriggerEvent
                {
                    Target = req.Target,
                    Damage = damage,
                    RandomSeed = seed
                });
            }

            reqs.RemoveAt(i);
        }

        //// 1. 拿攻击者的 pipeline 状态
        //if (!StateLookup.TryGetComponent(reqs.ElementAt(0).Attacker, out var pipeState))
        //{
        //    reqs.Clear();
        //    return;
        //}
        //// 2. 从 cache 拿构建好的 pipeline
        //if (!cache.TryGetValue(pipeState.BuiltHash, out var blobRef) || !blobRef.IsCreated)
        //{
        //    // 这帧还没 build 好，留到下帧再处理
        //    return;
        //}
        //var effectivePlayer = EnemyLookUp.HasComponent(reqEntity) ? Entity.Null : player;

        //var attacker = BulletLookUp.HasComponent(reqEntity) ? BulletLookUp[reqEntity].owner : reqEntity;

        //ref var pipeline = ref blobRef.Value;

        //// 每个 request 一个独立 rng，保证并行可复现
        //var rng = Random.CreateFromIndex((uint)entityIndex * 9176u ^ seed);

        //var hasPlayer = AttributeVectorLookUp.TryGetComponent(effectivePlayer, out var playerVector);
        //var hasAttacker = AttributeVectorLookUp.TryGetComponent(reqs.ElementAt(0).Attacker,out var attackerVector);

        //for (int i = reqs.Length - 1; i >= 0; i--)
        //{
        //    var req = reqs.ElementAt(i);
        //    // 3. 跑 pipeline
        //    float damage = req.baseDamage;
        //    bool isCrit = false;
        //    bool isBlocked = false;

        //    var hasTarget = AttributeVectorLookUp.TryGetComponent(req.Target, out var targetVector);

        //    for (int j = 0; j < pipeline.steps.Length; j++)
        //    {
        //        ref var step = ref pipeline.steps[j];

        //        if ((step.supportedTypes & req.damageType) == 0) continue;

        //        switch (step.type)
        //        {
        //            case DamageStepType.BlendPlayerAttack:
        //                float playerAttack = 0f;
        //                if (hasPlayer)
        //                {
        //                    playerAttack = playerVector.Current[(int)AttributeType.Attack];
        //                }
        //                damage += playerAttack;
        //                break;
        //            case DamageStepType.BaseDamage:
        //                damage += step.value;
        //                break;
        //            case DamageStepType.Crit:
        //                float critRate = 0f, critDamage = 0f;
        //                if (hasAttacker)
        //                {
        //                    critRate = attackerVector.Current[(int)AttributeType.CritRate];
        //                    critDamage = attackerVector.Current[(int)AttributeType.CritDamage];
        //                }
        //                if (hasPlayer)
        //                {
        //                    critRate += playerVector.Current[(int)AttributeType.CritRate];
        //                    critDamage += playerVector.Current[(int)AttributeType.CritDamage];
        //                }
        //                if (rng.NextFloat() < critRate + step.value)
        //                {
        //                    damage *= (1f + critDamage);
        //                    isCrit = true;
        //                }
        //                break;
        //            case DamageStepType.Armor:
        //                // 这里应该获取的是req.Target的防御力
        //                float targetArmor = 0f;
        //                if (hasTarget)
        //                    targetArmor = targetVector.Current[(int)AttributeType.Armor];
        //                //step.value 可以表示"穿透"，比如 0.3 = 无视 30% 护甲
        //                float effective = targetArmor * (1f - step.value);
        //                damage = math.max(0f, damage - effective);
        //                if (damage <= 0f) isBlocked = true;
        //                break;
        //            case DamageStepType.Multiply:
        //                damage *= step.value;
        //                break;
        //        }
        //    }
        //    // 4. 发出结果事件 entity
        //    ecb.AppendToBuffer<DamageApplied>(sortKey, req.Target, new DamageApplied
        //    {
        //        Attacker = attacker,
        //        Target = req.Target,
        //        finalDamage = damage,
        //        isCrit = isCrit,
        //        isBlocked = isBlocked,
        //        damageType = req.damageType
        //    });

        //    if (OnDamagedLookup.HasBuffer(attacker))
        //    {
        //        ecb.AppendToBuffer<OnDamagedTriggerEvent>(sortKey, attacker, new OnDamagedTriggerEvent
        //        {
        //            Target = req.Target,
        //            Damage = damage,
        //            RandomSeed = seed
        //        });
        //    }

        //    // 5. 销毁请求
        //    reqs.RemoveAt(i);
        //}
    }
    private void ExecutePipeline(ref DamagePipelineBlob pipeline, DamageRequest req, DamageType damageType, ref float damage, ref bool isCrit, ref bool isBlocked, ref Random rng)
    {
        AttributeVector targetVector = default;
        AttributeVector attackerVector = default;
        AttributeVector playerVector = default;

        bool hasTarget = AttributeVectorLookUp.TryGetComponent(req.Target, out targetVector);

        bool hasAttacker = false;
        if (req.Attacker != Entity.Null)
        {
            hasAttacker = AttributeVectorLookUp.TryGetComponent(req.Attacker, out attackerVector);
        }

        bool hasPlayer = false;
        if (player != Entity.Null && EnemyLookUp.HasComponent(req.Target))
        {
            hasPlayer = AttributeVectorLookUp.TryGetComponent(player, out playerVector);
        }

        for (int i = 0; i < pipeline.steps.Length; i++)
        {
            ref var step = ref pipeline.steps[i];

            if ((step.supportedTypes & req.damageType) == 0) continue;

            switch (step.type)
            {
                case DamageStepType.BlendPlayerAttack:
                    float playerAttack = 0f;
                    if (hasPlayer)
                    {
                        playerAttack = playerVector.Current[(int)AttributeType.Attack];
                    }
                    damage += playerAttack;
                    break;
                case DamageStepType.BaseDamage:
                    damage += step.value;
                    break;
                case DamageStepType.Crit:
                    float critRate = 0f, critDamage = 0f;
                    if (hasAttacker)
                    {
                        critRate = attackerVector.Current[(int)AttributeType.CritRate];
                        critDamage = attackerVector.Current[(int)AttributeType.CritDamage];
                    }
                    if (hasPlayer)
                    {
                        critRate += playerVector.Current[(int)AttributeType.CritRate];
                        critDamage += playerVector.Current[(int)AttributeType.CritDamage];
                    }
                    if (rng.NextFloat() < critRate + step.value)
                    {
                        damage *= (1f + critDamage);
                        isCrit = true;
                    }
                    break;
                case DamageStepType.Armor:
                    // 这里应该获取的是req.Target的防御力
                    float targetArmor = 0f;
                    if (hasTarget)
                        targetArmor = targetVector.Current[(int)AttributeType.Armor];
                    //step.value 可以表示"穿透"，比如 0.3 = 无视 30% 护甲
                    float effective = targetArmor * (1f - step.value);
                    damage = math.max(0f, damage - effective);
                    if (damage <= 0f) isBlocked = true;
                    break;
                case DamageStepType.Multiply:
                    damage *= step.value;
                    break;
            }
        }
    }
}

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(PipelineBuildSystem))]
public partial struct DamageExecuteSystem : ISystem
{
    private ComponentLookup<AttackerPipelineState> _stateLookUp;
    private ComponentLookup<AttributeVector> _attributeVectorLookUp;
    private ComponentLookup<EnemyTag> _enemyLookUp;
    private BufferLookup<OnDamagedTriggerEvent> _onDamagedLookup;
    private ComponentLookup<BulletTag> _bulletLookup;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<PipelineCache>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _stateLookUp = state.GetComponentLookup<AttackerPipelineState>(true);
        _attributeVectorLookUp = state.GetComponentLookup<AttributeVector>(true);
        _enemyLookUp = state.GetComponentLookup<EnemyTag>(true);
        _onDamagedLookup = state.GetBufferLookup<OnDamagedTriggerEvent>();
        _bulletLookup = state.GetComponentLookup<BulletTag>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _stateLookUp.Update(ref state);
        _attributeVectorLookUp.Update(ref state);
        _enemyLookUp.Update(ref state);
        _onDamagedLookup.Update(ref state);
        _bulletLookup.Update(ref state);
        var cache = SystemAPI.GetSingleton<PipelineCache>();

        // 单帧 ECB，事件 entity 创建/销毁走这里
        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();
        SystemAPI.TryGetSingletonEntity<PlayerTag>(out var player);

        state.Dependency = new DamageExecuteJob
        {
            StateLookup = _stateLookUp,
            cache = cache.Map,
            ecb = ecb,
            player = player,
            AttributeVectorLookUp = _attributeVectorLookUp,
            EnemyLookUp = _enemyLookUp,
            OnDamagedLookup = _onDamagedLookup,
            BulletLookUp = _bulletLookup,
            seed = (uint)System.Environment.TickCount
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

//[UpdateAfter(typeof(DamageExecuteSystem))]
//[UpdateInGroup(typeof(PresentationSystemGroup))]
//public partial class ApplyDamageSystem : SystemBase
//{
//    protected override void OnUpdate()
//    {
//        var em = World.DefaultGameObjectInjectionWorld.EntityManager;
//        Entities.ForEach((Entity e, ref DynamicBuffer<DamageApplied> dmgs, ref Health hp) =>
//        {
//            for (int i = dmgs.Length - 1; i >= 0; i--)
//            {
//                var dmg = dmgs.ElementAt(i);
//                UnityEngine.Debug.Log(
//                    $"Hit {dmg.Target} dmg={dmg.finalDamage} crit={dmg.isCrit}"
//                );

//                // TODO: 扣血
//                // HP[dmg.Target] -= dmg.finalDamage;
//                hp.Value -= dmg.finalDamage;
//                if (hp.Value <= 0)
//                {
//                    if (dmg.Attacker != Entity.Null)
//                    {
//                        em.GetBuffer<OnKillTriggerEvent>(dmg.Attacker).Add(new OnKillTriggerEvent
//                        {
//                            Target = e,
//                            RandomSeed = 1
//                        });
//                    }
//                    em.SetComponentEnabled<DestroyEntityFlag>(e, true);
//                }


//                dmgs.RemoveAt(i);
//            }

//        }).WithoutBurst().Run();
//    }
//}

[BurstCompile]
public partial struct ApplyDamageJob : IJobEntity
{
    [ReadOnly] public ComponentLookup<AttributeVector> AttributeLookup;
    [ReadOnly] public BufferLookup<OnKillTriggerEvent> OnKillLookup;
    [ReadOnly] public ComponentLookup<DestroyEntityFlag> DestroyLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute(
        [ChunkIndexInQuery] int sortKey,
        Entity entity,
        ref DynamicBuffer<DamageApplied> damages,
        ref Health hp)
    {
        for (int i = damages.Length - 1; i >= 0; i--)
        {
            var damage = damages[i];
            var value = math.max(0f, damage.finalDamage);

            if ((damage.damageType & DamageType.Heal) != 0)
            {
                float maxHp = float.MaxValue;

                if (AttributeLookup.TryGetComponent(entity, out var attributes))
                {
                    maxHp = attributes.Current[(int)AttributeType.MaxHP];
                }

                hp.Value = math.min(hp.Value + value, maxHp);
                damages.RemoveAt(i);
                continue;
            }

            hp.Value -= value;

            if (hp.Value <= 0f)
            {
                if (damage.Attacker != Entity.Null && OnKillLookup.HasBuffer(damage.Attacker))
                {
                    ecb.AppendToBuffer(sortKey, damage.Attacker, new OnKillTriggerEvent
                    {
                        Target = entity,
                        RandomSeed = 1
                    });
                }

                if (DestroyLookup.HasComponent(entity))
                {
                    ecb.SetComponentEnabled<DestroyEntityFlag>(sortKey, entity, true);
                }
            }

            damages.RemoveAt(i);
        }
    }
}

[BurstCompile]
[UpdateAfter(typeof(DamageExecuteSystem))]
[UpdateInGroup(typeof(PresentationSystemGroup))]
public partial struct ApplyDamageSystem : ISystem
{
    private ComponentLookup<AttributeVector> _attributeLookup;
    private BufferLookup<OnKillTriggerEvent> _onKillLookup;
    private ComponentLookup<DestroyEntityFlag> _destroyLookup;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _attributeLookup = state.GetComponentLookup<AttributeVector>(true);
        _onKillLookup = state.GetBufferLookup<OnKillTriggerEvent>(true);
        _destroyLookup = state.GetComponentLookup<DestroyEntityFlag>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _attributeLookup.Update(ref state);
        _onKillLookup.Update(ref state);
        _destroyLookup.Update(ref state);

        var ecb = SystemAPI
            .GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged)
            .AsParallelWriter();

        state.Dependency = new ApplyDamageJob
        {
            AttributeLookup = _attributeLookup,
            OnKillLookup = _onKillLookup,
            DestroyLookup = _destroyLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}