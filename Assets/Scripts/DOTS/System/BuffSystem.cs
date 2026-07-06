using System.Diagnostics;
using System.Globalization;
using BuffUtility;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics.Systems;
using UnityEngine.Video;
using static UnityEngine.EventSystems.EventTrigger;

#region BuffUtility
namespace BuffUtility
{
    public static class BuffRuntimeUtility
    {
        public static bool TryGetBuffDefinition(BlobAssetReference<BuffDatabaseBlob> db, int buffId, out BuffDefinitionBlob def)
        {
            ref var buffs = ref db.Value.Buffs;

            for (int i = 0; i < buffs.Length; i++)
            {
                if (buffs[i].BuffId == buffId)
                {
                    def = buffs[i];
                    return true;
                }
            }

            def = default;
            return false;
        }

        public static int FindBuffIndex(DynamicBuffer<BuffInstance> buffs, int buffId)
        {
            for (int i = 0; i < buffs.Length; i++)
            {
                if (buffs[i].BuffId == buffId)
                    return i;
            }

            return -1;
        }
        public static FixedString32Bytes MakeBuffSource(int buffId)
        {
            var s = new FixedString32Bytes("Buff:");
            s.Append(buffId);
            return s;
        }
        public static bool IsBuffSource(FixedString32Bytes source)
        {
            return source.StartsWith(new FixedString32Bytes("Buff:"));
        }
        public static float GetStackAttributeValue(BuffEffectBlob effect, int stack)
        {
            switch (effect.AttributeOp)
            {
                case ModOp.Add:
                    return effect.AttributeValue * stack;
                case ModOp.Mul:
                    return math.pow(effect.AttributeValue, stack);
                case ModOp.Override:
                    return effect.AttributeValue;
                default:
                    return effect.AttributeValue;
            }
        }
        public static float GetStackPipelineValue(BuffEffectBlob effect, int stack)
        {
            switch (effect.DamageStepType)
            {
                case DamageStepType.Multiply:
                    return math.pow(effect.PipelineValue, stack);
                default:
                    return effect.PipelineValue;
            }
        }
        public static bool EnsureTriggerReadyTimeVectorLength(ref BuffInstance buff, float now)
        {
            bool dirty = false;
            while (buff.TriggerReadyTime.Length < (int)BuffTriggerPoint.Count)
            {
                buff.TriggerReadyTime.Add(now);
                dirty = true;
            }
            return dirty;
        }
        public static bool PassChance(float chance, uint seed, int buffId, int effectIndex)
        {
            if (chance >= 1f) return true;
            if (chance <= 0f) return false;

            uint mixedSeed = math.max(1u, seed ^ (uint)(buffId * 73856093) ^ (uint)(effectIndex * 19349663));

            var random = new Unity.Mathematics.Random(mixedSeed);
            return random.NextFloat() <= chance;
        }
        public static void TriggerAddBuff(EntityCommandBuffer.ParallelWriter ecb, int sortKey, Entity target, Entity source, int buffId, int stack)
        {
            ecb.AppendToBuffer(sortKey, target, new ApplyBuffRequest
            {
                BuffId = buffId,
                Source = source,
                Stack = stack
            });
        }
        public static void TriggerAddDamage(EntityCommandBuffer.ParallelWriter ecb, int sortKey,Entity attacker, Entity target,Entity pipelineOwner, float value,DamageType damageType)
        {
            ecb.AppendToBuffer(sortKey, attacker, new DamageRequest
            {
                Attacker = attacker,
                Target = target,
                PipelineOwner = pipelineOwner,
                baseDamage = value,
                damageType = damageType
            });
        }
        public static void TriggerHeal(EntityCommandBuffer.ParallelWriter ecb, int sortKey, Entity attacker, Entity target, Entity pipelineOwner, float value, DamageType damageType)
        {
            ecb.AppendToBuffer(sortKey, attacker, new DamageRequest
            {
                Attacker = attacker,
                Target = target,
                PipelineOwner = pipelineOwner,
                baseDamage = value,
                damageType = damageType
            });
        }
    }
}
#endregion

#region BuffInit
[BurstCompile]
[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class BuffInitSystem : SystemBase
{
    private int version = 0;
    protected override void OnCreate()
    {
        RequireForUpdate<BuffDatabaseReady>();
    }
    protected override void OnUpdate()
    {
        if (!BuffRuntimeStore.IsReady) return;

        if (version == BuffRuntimeStore.Version) return;

        var db = BuffRuntimeStore.Database;

        if (!db.IsCreated)
        {
            UnityEngine.Debug.LogError("BuffRuntimeStore.Database is not created.");
            return;
        }

        var em = EntityManager;

        var query = em.CreateEntityQuery(typeof(BuffDatabaseRef));

        if (query.IsEmpty)
        {
            var entity = em.CreateEntity(typeof(BuffDatabaseRef));
            em.SetComponentData(entity, new BuffDatabaseRef
            {
                Value = db
            });
        }
        else
        {
            var entity = query.GetSingletonEntity();

            var oldRef = em.GetComponentData<BuffDatabaseRef>(entity);

            em.SetComponentData<BuffDatabaseRef>(entity, new BuffDatabaseRef
            {
                Value = db
            });
        }
        query.Dispose();

        version = BuffRuntimeStore.Version;
    }
}
#endregion

#region BuffApply
[BurstCompile]
public partial struct BuffApplyJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;
    [ReadOnly] public BufferLookup<OnBuffApplyTriggerEvent> OnBuffApplyLookup;

    public EntityCommandBuffer.ParallelWriter ecb;
    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity entity, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<ApplyBuffRequest> reqs)
    {
        for (int i = 0; i < reqs.Length; i++)
        {
            var req = reqs[i];

            if (!BuffRuntimeUtility.TryGetBuffDefinition(db, req.BuffId, out var def))
                continue;

            int addStack = math.max(1, req.Stack);
            int index = BuffRuntimeUtility.FindBuffIndex(buffs, req.BuffId);

            if (OnBuffApplyLookup.HasBuffer(entity))
            {
                ecb.AppendToBuffer(chunkIndex, entity, new OnBuffApplyTriggerEvent
                {
                    AppliedBuffId = req.BuffId,
                    Source = req.Source,
                    RandomSeed = (uint)chunkIndex
                });
            }

            if (index < 0)
            {
                buffs.Add(new BuffInstance
                {
                    BuffId = req.BuffId,
                    Source = req.Source,
                    Stack = math.min(addStack, def.MaxStack),
                    StartTime = now,
                    ExpireTime = def.Duration == 0 ? 0 : now + def.Duration,
                    NextTickTime = now
                });
                continue;
            }

            var buff = buffs[index];
            switch (def.StackPolicy)
            {
                case BuffStackPolicy.RefreshDuration:
                    buff.ExpireTime = now + def.Duration;
                    break;
                case BuffStackPolicy.AddStackRefresh:
                    buff.Stack = math.min(buff.Stack + addStack, def.MaxStack);
                    buff.ExpireTime = now + def.Duration;
                    break;
                case BuffStackPolicy.AddStackNoRefresh:
                    buff.Stack = math.min(buff.Stack + addStack, def.MaxStack);
                    break;
                case BuffStackPolicy.Replace:
                    buff.Source = req.Source;
                    buff.Stack = math.min(addStack, def.MaxStack);
                    buff.StartTime = now;
                    buff.ExpireTime = def.Duration == 0 ? 0 : now + def.Duration;
                    buff.NextTickTime = now;
                    break;
                case BuffStackPolicy.IgnoreIfExists:
                    break;
            }
            buffs[index] = buff;
        }
        reqs.Clear();
    }
}
[BurstCompile]
public partial struct BuffApplySystem : ISystem
{
    private BufferLookup<OnBuffApplyTriggerEvent> _onBuffApplyLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _onBuffApplyLookup = state.GetBufferLookup<OnBuffApplyTriggerEvent>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _onBuffApplyLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new BuffApplyJob
        {
            now = (float)now,
            db = db,
            OnBuffApplyLookup = _onBuffApplyLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffExpire
[BurstCompile]
public partial struct BuffExpireJob : IJobEntity
{
    public float now;
    [ReadOnly] public BufferLookup<OnBuffExpireTriggerEvent> OnBuffExpireLookup;

    public EntityCommandBuffer.ParallelWriter ecb;
    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex,Entity entity, ref DynamicBuffer<BuffInstance> buffs)
    {
        for (int i = buffs.Length - 1; i >= 0; i--)
        {
            var buff = buffs[i];

            if (buff.ExpireTime > 0f && buff.ExpireTime <= now)
            {
                if (OnBuffExpireLookup.HasBuffer(entity))
                {
                    ecb.AppendToBuffer(chunkIndex, entity, new OnBuffExpireTriggerEvent
                    {
                        ExpiredBuffId = buff.BuffId,
                        Source = buff.Source,
                        RandomSeed = (uint)chunkIndex
                    });
                }
                buffs.RemoveAt(i);
            }
        }
    }
}
[BurstCompile]
[UpdateAfter(typeof(BuffApplySystem))]
public partial struct BuffExpireSystem : ISystem
{
    private BufferLookup<OnBuffExpireTriggerEvent> _onBuffExpireLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _onBuffExpireLookup = state.GetBufferLookup<OnBuffExpireTriggerEvent>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _onBuffExpireLookup.Update(ref state);

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        var now = SystemAPI.Time.ElapsedTime;
        state.Dependency = new BuffExpireJob
        {
            now = (float)now,
            OnBuffExpireLookup = _onBuffExpireLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffAttribute
[BurstCompile]
public partial struct BuffAttributeModifierJob : IJobEntity
{
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;
    [BurstCompile]
    void Execute(in DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<AttributeModifier> modifiers)
    {
        for (int i = modifiers.Length - 1; i >= 0; i--)
        {
            if (BuffRuntimeUtility.IsBuffSource(modifiers[i].Source))
                modifiers.RemoveAt(i);
        }
        for (int i = 0; i < buffs.Length; i++)
        {
            var buff = buffs[i];

            if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                continue;

            ref var effects = ref def.Effects;
            for (int j = 0; j < effects.Length; j++)
            {
                var effect = effects[j];

                if (effect.Type != BuffEffectType.AttributeModifier)
                    continue;

                modifiers.Add(new AttributeModifier
                {
                    Attribute = effect.Attribute,
                    Op = effect.AttributeOp,
                    Value = BuffRuntimeUtility.GetStackAttributeValue(effect, buff.Stack),
                    ExpireTime = buff.ExpireTime,
                    Source = BuffRuntimeUtility.MakeBuffSource(buff.BuffId),
                });
            }
        }
    }
}
[BurstCompile]
[UpdateAfter(typeof(BuffExpireSystem))]
[UpdateBefore(typeof(AttributeAggregateSystem))]
public partial struct BuffAttributeModifierSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        state.Dependency = new BuffAttributeModifierJob
        {
            db = db
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffState
[BurstCompile]
public partial struct BuffStateJob : IJobEntity
{
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;
    [BurstCompile]
    void Execute(in DynamicBuffer<BuffInstance> buffs, ref ControlStateVector control)
    {
        for (int i = 0; i < (int)ControlStateType.Count; i++)
        {
            control.Vector[i] = false;
        }

        for (int i = 0; i < buffs.Length; i++)
        {
            var buff = buffs[i];

            if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                continue;
            for (int j = 0; j < def.Effects.Length; j++)
            {
                var effect = def.Effects[j];

                if (effect.Type != BuffEffectType.State)
                    continue;

                int index = (int)effect.StateType;

                if (index < 0 || index >= control.Vector.Length)
                    continue;
                control.Vector[index] = true;
            }
        }
    }
}
[BurstCompile]
[UpdateAfter(typeof(BuffExpireSystem))]
public partial struct BuffStateSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        state.Dependency = new BuffStateJob
        {
            db = db
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffPipeline
[BurstCompile]
public partial struct BuffDamagePipelinePatchJob : IJobEntity
{
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;
    [BurstCompile]
    void Execute(in DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<PipelinePatch> patches)
    {
        for (int i = patches.Length - 1; i >= 0; i--)
        {
            if (BuffRuntimeUtility.IsBuffSource(patches[i].source))
                patches.RemoveAt(i);
        }
        for (int i = 0; i < buffs.Length; i++)
        {
            var buff = buffs[i];

            if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                continue;

            ref var effects = ref def.Effects;

            for (int j = 0; j < effects.Length; j++)
            {
                var effect = effects[j];

                if (effect.Type != BuffEffectType.DamagePipelinePatch)
                    continue;

                patches.Add(new PipelinePatch
                {
                    pipelineId = effect.PipelineId,
                    id = effect.PipelinePatchId,
                    patchType = effect.PatchType,
                    damageType = effect.DamageStepType,
                    priority = effect.PipelinePriority,
                    supportedTypes = effect.supportedTypes==DamageType.None?DamageType.AllDamage:effect.supportedTypes,
                    source = BuffRuntimeUtility.MakeBuffSource(buff.BuffId),
                    value = BuffRuntimeUtility.GetStackPipelineValue(effect, buff.Stack)
                });
            }
        }
    }
}
[BurstCompile]
[UpdateAfter(typeof(BuffExpireSystem))]
[UpdateBefore(typeof(PatchDirtySystem))]
public partial struct BuffDamagePipelinePatchSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        state.Dependency = new BuffDamagePipelinePatchJob
        {
            db = db
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffPeriodic
[BurstCompile]
public partial struct BuffPeriodicJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;
    [ReadOnly] public BufferLookup<DamageRequest> DamageRequestLookup;
    [BurstCompile]
    void Execute(Entity entity, ref DynamicBuffer<BuffInstance> buffs)
    {
        for (int i = 0; i < buffs.Length; i++)
        {
            var buff = buffs[i];

            if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                continue;
            ref var effects = ref def.Effects;

            for (int j = 0; j < effects.Length; j++)
            {
                var effect = effects[j];

                if (effect.Type != BuffEffectType.PeriodicHeal && effect.Type != BuffEffectType.PeriodicDamage)
                    continue;

                if (now < buff.NextTickTime)
                    continue;

                var attacker = buff.Source != Entity.Null ? buff.Source : entity;
                var damageType = effect.EffectDamageType;

                if (DamageRequestLookup.HasBuffer(attacker))
                {
                    var damageRequests = DamageRequestLookup[attacker];

                    damageRequests.Add(new DamageRequest
                    {
                        Attacker = attacker,
                        Target = entity,
                        PipelineOwner = attacker,
                        baseDamage = effect.TickValue * buff.Stack,
                        damageType = damageType
                    });
                }

                buff.NextTickTime = now + effect.TickInterval;
                buffs[i] = buff;
            }
        }

    }
}
[BurstCompile]
[UpdateAfter(typeof(BuffExpireSystem))]
[UpdateBefore(typeof(DamageExecuteSystem))]
public partial struct BuffPeriodicSystem : ISystem
{
    private BufferLookup<DamageRequest> _damageRequestLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();

        _damageRequestLookup = state.GetBufferLookup<DamageRequest>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _damageRequestLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        state.Dependency = new BuffPeriodicJob
        {
            DamageRequestLookup = _damageRequestLookup,
            now = (float)now,
            db = db
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion

#region BuffTrigger
#region OnHit
[BurstCompile]
public partial struct OnHitBuffTriggerJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;

    [ReadOnly] public BufferLookup<ApplyBuffRequest> ApplyBuffLookup;
    [ReadOnly] public BufferLookup<DamageApplied> DamageLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity owner, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<OnHitTriggerEvent> events)
    {
        for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
        {
            var evt = events[eventIndex];

            for (int buffIndex = 0; buffIndex < buffs.Length; buffIndex++)
            {
                var buff = buffs[buffIndex];

                if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                    continue;

                for (int effectIndex = 0; effectIndex < def.Effects.Length; effectIndex++)
                {
                    var effect = def.Effects[effectIndex];

                    if (effect.Type != BuffEffectType.Trigger)
                        continue;

                    if (effect.TriggerPoint != BuffTriggerPoint.OnHit)
                        continue;

                    if (BuffRuntimeUtility.EnsureTriggerReadyTimeVectorLength(ref buff, now))
                    {
                        buffs[buffIndex] = buff;
                    }
                    if (now < buff.TriggerReadyTime[(int)BuffTriggerPoint.OnHit])
                        continue;

                    if (!BuffRuntimeUtility.PassChance(effect.TriggerChance, evt.RandomSeed, buff.BuffId, effectIndex))
                        continue;

                    ExecuteOnHitAction(chunkIndex, owner, evt, effect, buff.Stack);

                    buff.TriggerReadyTime[(int)BuffTriggerPoint.OnHit] = now + effect.TriggerCooldown;
                    buffs[buffIndex] = buff;
                }
            }
        }
        events.Clear();
    }
    private void ExecuteOnHitAction(int sortKey, Entity owner, OnHitTriggerEvent evt, BuffEffectBlob effect, int stack)
    {
        switch (effect.TriggerAction)
        {
            case BuffTriggerActionType.ApplyBuffToSelf:
                if (ApplyBuffLookup.HasBuffer(owner))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, owner, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.ApplyBuffToTarget:
                if (ApplyBuffLookup.HasBuffer(evt.Target))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, evt.Target, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.AddDamageToTarget:
                if (DamageLookup.HasBuffer(evt.Target))
                {
                    BuffRuntimeUtility.TriggerAddDamage(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                }
                break;
            case BuffTriggerActionType.HealSelf:
                BuffRuntimeUtility.TriggerHeal(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                break;
        }
    }
}
[BurstCompile]
[UpdateAfter(typeof(PhysicsSystemGroup))]
[UpdateBefore(typeof(BuffApplySystem))]
public partial struct OnHitBuffTriggerSystem : ISystem
{
    private BufferLookup<ApplyBuffRequest> _applyBuffLookup;
    private BufferLookup<DamageApplied> _damageLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _applyBuffLookup = state.GetBufferLookup<ApplyBuffRequest>();
        _damageLookup = state.GetBufferLookup<DamageApplied>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _applyBuffLookup.Update(ref state);
        _damageLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new OnHitBuffTriggerJob
        {
            now = (float)now,
            db = db,
            ApplyBuffLookup = _applyBuffLookup,
            DamageLookup = _damageLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion
#region OnDamaged
[BurstCompile]
public partial struct OnDamagedBuffTriggerJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;

    [ReadOnly] public BufferLookup<ApplyBuffRequest> ApplyBuffLookup;
    [ReadOnly] public BufferLookup<DamageApplied> DamageLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity owner, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<OnDamagedTriggerEvent> events)
    {
        for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
        {
            var evt = events[eventIndex];

            for (int buffIndex = 0; buffIndex < buffs.Length; buffIndex++)
            {
                var buff = buffs[buffIndex];

                if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                    continue;

                for (int effectIndex = 0; effectIndex < def.Effects.Length; effectIndex++)
                {
                    var effect = def.Effects[effectIndex];

                    if (effect.Type != BuffEffectType.Trigger)
                        continue;

                    if (effect.TriggerPoint != BuffTriggerPoint.OnDamaged)
                        continue;

                    if (BuffRuntimeUtility.EnsureTriggerReadyTimeVectorLength(ref buff, now))
                    {
                        buffs[buffIndex] = buff;
                    }
                    if (now < buff.TriggerReadyTime[(int)BuffTriggerPoint.OnDamaged])
                        continue;

                    if (!BuffRuntimeUtility.PassChance(effect.TriggerChance, evt.RandomSeed, buff.BuffId, effectIndex))
                        continue;

                    ExecuteOnDamagedAction(chunkIndex, owner, evt, effect, buff.Stack);

                    buff.TriggerReadyTime[(int)BuffTriggerPoint.OnDamaged] = now + effect.TriggerCooldown;
                    buffs[buffIndex] = buff;
                }
            }
        }
        events.Clear();
    }
    private void ExecuteOnDamagedAction(int sortKey,Entity owner, OnDamagedTriggerEvent evt, BuffEffectBlob effect, int stack)
    {
        switch (effect.TriggerAction)
        {
            case BuffTriggerActionType.ApplyBuffToSelf:
                if (ApplyBuffLookup.HasBuffer(owner))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, owner, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.ApplyBuffToTarget:
                if (ApplyBuffLookup.HasBuffer(evt.Target))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, evt.Target, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.AddDamageToTarget:
                if (DamageLookup.HasBuffer(evt.Target))
                {
                    BuffRuntimeUtility.TriggerAddDamage(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                }
                break;
            case BuffTriggerActionType.HealSelf:
                BuffRuntimeUtility.TriggerHeal(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                break;
        }
    }
}
[BurstCompile]
[UpdateBefore(typeof(ApplyDamageSystem))]
[UpdateAfter(typeof(DamageExecuteSystem))]
public partial struct OnDamagedBuffTriggerSystem : ISystem
{
    private BufferLookup<ApplyBuffRequest> _applyBuffLookup;
    private BufferLookup<DamageApplied> _damageLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _applyBuffLookup = state.GetBufferLookup<ApplyBuffRequest>();
        _damageLookup = state.GetBufferLookup<DamageApplied>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _applyBuffLookup.Update(ref state);
        _damageLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new OnDamagedBuffTriggerJob
        {
            now = (float)now,
            db = db,
            ApplyBuffLookup = _applyBuffLookup,
            DamageLookup = _damageLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion
#region OnKill
[BurstCompile]
public partial struct OnKillBuffTriggerJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;

    [ReadOnly] public BufferLookup<ApplyBuffRequest> ApplyBuffLookup;
    [ReadOnly] public BufferLookup<DamageApplied> DamageLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity owner, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<OnKillTriggerEvent> events)
    {
        for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
        {
            var evt = events[eventIndex];

            for (int buffIndex = 0; buffIndex < buffs.Length; buffIndex++)
            {
                var buff = buffs[buffIndex];

                if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                    continue;

                for (int effectIndex = 0; effectIndex < def.Effects.Length; effectIndex++)
                {
                    var effect = def.Effects[effectIndex];

                    if (effect.Type != BuffEffectType.Trigger)
                        continue;

                    if (effect.TriggerPoint != BuffTriggerPoint.OnKill)
                        continue;

                    if (BuffRuntimeUtility.EnsureTriggerReadyTimeVectorLength(ref buff, now))
                    {
                        buffs[buffIndex] = buff;
                    }
                    if (now < buff.TriggerReadyTime[(int)BuffTriggerPoint.OnKill])
                        continue;

                    if (!BuffRuntimeUtility.PassChance(effect.TriggerChance, evt.RandomSeed, buff.BuffId, effectIndex))
                        continue;

                    ExecuteOnKillAction(chunkIndex, owner, evt, effect, buff.Stack);

                    buff.TriggerReadyTime[(int)BuffTriggerPoint.OnKill] = now + effect.TriggerCooldown;
                    buffs[buffIndex] = buff;
                }
            }
        }
        events.Clear();
    }
    private void ExecuteOnKillAction(int sortKey, Entity owner, OnKillTriggerEvent evt, BuffEffectBlob effect, int stack)
    {
        switch (effect.TriggerAction)
        {
            case BuffTriggerActionType.ApplyBuffToSelf:
                if (ApplyBuffLookup.HasBuffer(owner))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, owner, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.HealSelf:
                BuffRuntimeUtility.TriggerHeal(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                break;
        }
    }
}
[BurstCompile]
[UpdateBefore(typeof(BuffApplySystem))]
public partial struct OnKillBuffTriggerSystem : ISystem
{
    private BufferLookup<ApplyBuffRequest> _applyBuffLookup;
    private BufferLookup<DamageApplied> _damageLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _applyBuffLookup = state.GetBufferLookup<ApplyBuffRequest>();
        _damageLookup = state.GetBufferLookup<DamageApplied>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _applyBuffLookup.Update(ref state);
        _damageLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new OnKillBuffTriggerJob
        {
            now = (float)now,
            db = db,
            ApplyBuffLookup = _applyBuffLookup,
            DamageLookup = _damageLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion
#region OnBuffApply
[BurstCompile]
public partial struct OnBuffApplyBuffTriggerJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;

    [ReadOnly] public BufferLookup<ApplyBuffRequest> ApplyBuffLookup;
    [ReadOnly] public BufferLookup<DamageApplied> DamageLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity owner, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<OnBuffApplyTriggerEvent> events)
    {
        for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
        {
            var evt = events[eventIndex];

            for (int buffIndex = 0; buffIndex < buffs.Length; buffIndex++)
            {
                var buff = buffs[buffIndex];

                if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                    continue;

                for (int effectIndex = 0; effectIndex < def.Effects.Length; effectIndex++)
                {
                    var effect = def.Effects[effectIndex];

                    if (effect.Type != BuffEffectType.Trigger)
                        continue;

                    if (effect.TriggerPoint != BuffTriggerPoint.OnBuffApply)
                        continue;

                    if (effect.ListenBuffId != evt.AppliedBuffId)
                        continue;

                    if (BuffRuntimeUtility.EnsureTriggerReadyTimeVectorLength(ref buff, now))
                    {
                        buffs[buffIndex] = buff;
                    }
                    if (now < buff.TriggerReadyTime[(int)BuffTriggerPoint.OnBuffApply])
                        continue;

                    if (!BuffRuntimeUtility.PassChance(effect.TriggerChance, evt.RandomSeed, buff.BuffId, effectIndex))
                        continue;

                    ExecuteOnBuffApplyAction(chunkIndex, owner, evt, effect, buff.Stack);

                    buff.TriggerReadyTime[(int)BuffTriggerPoint.OnBuffApply] = now + effect.TriggerCooldown;
                    buffs[buffIndex] = buff;
                }
            }
        }
        events.Clear();
    }
    private void ExecuteOnBuffApplyAction(int sortKey, Entity owner, OnBuffApplyTriggerEvent evt, BuffEffectBlob effect, int stack)
    {
        switch (effect.TriggerAction)
        {
            case BuffTriggerActionType.ApplyBuffToSelf:
                if (ApplyBuffLookup.HasBuffer(owner))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, owner, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.HealSelf:
                BuffRuntimeUtility.TriggerHeal(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                break;
        }
    }
}
//处理上一帧的
[BurstCompile]
[UpdateBefore(typeof(BuffApplySystem))]
public partial struct OnBuffApplyBuffTriggerSystem : ISystem
{
    private BufferLookup<ApplyBuffRequest> _applyBuffLookup;
    private BufferLookup<DamageApplied> _damageLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _applyBuffLookup = state.GetBufferLookup<ApplyBuffRequest>();
        _damageLookup = state.GetBufferLookup<DamageApplied>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _applyBuffLookup.Update(ref state);
        _damageLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new OnBuffApplyBuffTriggerJob
        {
            now = (float)now,
            db = db,
            ApplyBuffLookup = _applyBuffLookup,
            DamageLookup = _damageLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion
#region OnBuffExpire
[BurstCompile]
public partial struct OnBuffExpireBuffTriggerJob : IJobEntity
{
    public float now;
    [ReadOnly] public BlobAssetReference<BuffDatabaseBlob> db;

    [ReadOnly] public BufferLookup<ApplyBuffRequest> ApplyBuffLookup;
    [ReadOnly] public BufferLookup<DamageApplied> DamageLookup;

    public EntityCommandBuffer.ParallelWriter ecb;

    [BurstCompile]
    void Execute([ChunkIndexInQuery] int chunkIndex, Entity owner, ref DynamicBuffer<BuffInstance> buffs, ref DynamicBuffer<OnBuffExpireTriggerEvent> events)
    {
        for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
        {
            var evt = events[eventIndex];

            for (int buffIndex = 0; buffIndex < buffs.Length; buffIndex++)
            {
                var buff = buffs[buffIndex];

                if (!BuffRuntimeUtility.TryGetBuffDefinition(db, buff.BuffId, out var def))
                    continue;

                for (int effectIndex = 0; effectIndex < def.Effects.Length; effectIndex++)
                {
                    var effect = def.Effects[effectIndex];

                    if (effect.Type != BuffEffectType.Trigger)
                        continue;

                    if (effect.TriggerPoint != BuffTriggerPoint.OnBuffExpire)
                        continue;

                    if (effect.ListenBuffId != evt.ExpiredBuffId)
                        continue;

                    if (BuffRuntimeUtility.EnsureTriggerReadyTimeVectorLength(ref buff, now))
                    {
                        buffs[buffIndex] = buff;
                    }
                    if (now < buff.TriggerReadyTime[(int)BuffTriggerPoint.OnBuffExpire])
                        continue;

                    if (!BuffRuntimeUtility.PassChance(effect.TriggerChance, evt.RandomSeed, buff.BuffId, effectIndex))
                        continue;

                    ExecuteOnBuffExpireAction(chunkIndex, owner, evt, effect, buff.Stack);

                    buff.TriggerReadyTime[(int)BuffTriggerPoint.OnBuffExpire] = now + effect.TriggerCooldown;
                    buffs[buffIndex] = buff;
                }
            }
        }
        events.Clear();
    }
    private void ExecuteOnBuffExpireAction(int sortKey, Entity owner, OnBuffExpireTriggerEvent evt, BuffEffectBlob effect, int stack)
    {
        switch (effect.TriggerAction)
        {
            case BuffTriggerActionType.ApplyBuffToSelf:
                if (ApplyBuffLookup.HasBuffer(owner))
                {
                    BuffRuntimeUtility.TriggerAddBuff(ecb, sortKey, owner, owner, effect.TriggerBuffId, stack * effect.TriggerBuffStack);
                }
                break;
            case BuffTriggerActionType.HealSelf:
                BuffRuntimeUtility.TriggerHeal(ecb, sortKey, owner, owner, owner, effect.TriggerValue * stack, effect.EffectDamageType);
                break;
        }
    }
}
// 处理上一帧的
[BurstCompile]
[UpdateBefore(typeof(BuffApplySystem))]
public partial struct OnBuffExpireBuffTriggerSystem : ISystem
{
    private BufferLookup<ApplyBuffRequest> _applyBuffLookup;
    private BufferLookup<DamageApplied> _damageLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BuffDatabaseRef>();
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _applyBuffLookup = state.GetBufferLookup<ApplyBuffRequest>();
        _damageLookup = state.GetBufferLookup<DamageApplied>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _applyBuffLookup.Update(ref state);
        _damageLookup.Update(ref state);

        var now = SystemAPI.Time.ElapsedTime;
        var db = SystemAPI.GetSingleton<BuffDatabaseRef>().Value;

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged).AsParallelWriter();

        state.Dependency = new OnBuffExpireBuffTriggerJob
        {
            now = (float)now,
            db = db,
            ApplyBuffLookup = _applyBuffLookup,
            DamageLookup = _damageLookup,
            ecb = ecb
        }.ScheduleParallel(state.Dependency);
    }
}
#endregion
#endregion