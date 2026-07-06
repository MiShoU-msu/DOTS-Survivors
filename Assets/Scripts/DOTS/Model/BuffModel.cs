using Unity.Collections;
using Unity.Entities;

public enum BuffEffectType : byte
{
    AttributeModifier,//修改属性
    DamagePipelinePatch,//修改伤害链流程
    PeriodicDamage,//周期性伤害
    PeriodicHeal,//周期性回血
    State,//状态类
    Trigger//触发类
}
public enum BuffStackPolicy : byte
{
    RefreshDuration,     // 已存在则刷新时间
    AddStackRefresh,     // 增加层数并刷新时间
    AddStackNoRefresh,   // 增加层数但不刷新
    Replace,             // 新 Buff 覆盖旧 Buff
    IgnoreIfExists       // 已存在则忽略
}
public enum ControlStateType : byte
{
    DisableMove = 0,
    Count
}
public struct ControlStateVector : IComponentData
{
    public FixedList128Bytes<bool> Vector;
}
public struct ApplyBuffRequest : IBufferElementData
{
    public Entity Source;
    public int Stack;
    public int BuffId;
}
public struct BuffInstance : IBufferElementData
{
    public int BuffId;
    public Entity Source;
    public int Stack;
    public float StartTime;
    public float ExpireTime;
    public float NextTickTime;

    public FixedList64Bytes<float> TriggerReadyTime;
}
public struct BuffEffectBlob
{
    public BuffEffectType Type;

    // AttributeModifier
    public AttributeType Attribute;
    public ModOp AttributeOp;
    public float AttributeValue;

    // PipelinePatch
    public int PipelineId;
    public int PipelinePatchId;
    public PipelinePatchType PatchType;
    public DamageStepType DamageStepType;
    public DamageType supportedTypes;
    public float PipelineValue;
    public int PipelinePriority;

    // Periodic
    public float TickInterval;
    public float TickValue;
    public DamageType EffectDamageType;

    // State
    public ControlStateType StateType;

    //Trigger
    public BuffTriggerPoint TriggerPoint;
    public BuffTriggerActionType TriggerAction;

    public int TriggerBuffId;
    public int ListenBuffId;
    public int TriggerBuffStack;
    public float TriggerValue;
    public float TriggerChance; //[0,1]，概率事件成功率
    public float TriggerCooldown;
}
public struct BuffDefinitionBlob
{
    public int BuffId;
    public FixedString64Bytes Name;
    public float Duration;
    public int MaxStack;
    public BuffStackPolicy StackPolicy;
    public FixedList512Bytes<BuffEffectBlob> Effects;
}

public struct BuffDatabaseBlob
{
    public BlobArray<BuffDefinitionBlob> Buffs;
}

public struct BuffDatabaseRef : IComponentData
{
    public BlobAssetReference<BuffDatabaseBlob> Value;
}
public struct BuffDatabaseReady : IComponentData
{
    public int Version;
}

public enum BuffTriggerPoint : byte
{
    OnHit = 0,
    OnDamaged = 1,
    OnKill = 2,
    OnBuffApply = 3,
    OnBuffExpire = 4,
    Count
}
public enum BuffTriggerActionType : byte
{
    ApplyBuffToSelf,
    ApplyBuffToTarget,
    ApplyBuffToAttacker,
    AddDamageToTarget,
    HealSelf
}
#region BuffTriggerEvent
public struct OnHitTriggerEvent : IBufferElementData
{
    public Entity Target;
    public float Damage;
    public uint RandomSeed;
}
//OnBeHitTriggerEvent

public struct OnDamagedTriggerEvent : IBufferElementData
{
    public Entity Target;
    public float Damage;
    public uint RandomSeed;
}
//OnBeDamagedTriggerEvent

public struct OnKillTriggerEvent : IBufferElementData
{
    public Entity Target;
    public uint RandomSeed;
}
//OnBeKilledTriggerEvent

public struct OnBuffApplyTriggerEvent : IBufferElementData
{
    public int AppliedBuffId;
    public Entity Source;
    public uint RandomSeed;
}

public struct OnBuffExpireTriggerEvent : IBufferElementData
{
    public int ExpiredBuffId;
    public Entity Source;
    public uint RandomSeed;
}
#endregion