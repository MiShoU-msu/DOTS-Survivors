using Unity.Entities;
using Unity.Collections;

[System.Flags]
public enum DamageType : uint
{
    None = 0,
    Physical = 1<<0,
    Fire = 1<<1,
    Poison = 1<<2,
    Heal=1<<3,

    AllDamage = Physical|Fire|Poison,
    All = uint.MaxValue
}

public struct DamageRequest : IBufferElementData
{
    public Entity Attacker;       // 提供 pipeline 数据的实体（武器/玩家）
    public Entity Target;         // 受击实体
    public float baseDamage;
    public Entity PipelineOwner;
    public DamageType damageType;
}

public struct DamageApplied : IBufferElementData
{
    public Entity Attacker;
    public Entity Target;
    public float finalDamage;
    public bool isCrit;
    public bool isBlocked;
    public DamageType damageType;
}

// ============ 攻击者身上 ============
public struct BasePipelineRef : IComponentData
{
    public int pipelineId;
    public BlobAssetReference<DamagePipelineBlob> Value;
}

// 跟踪 patches 的变更，BuiltHash 给 Execute 用，CurrentHash 由 PatchDirtySystem 维护
public struct AttackerPipelineState : IComponentData
{
    public int CurrentHash;   // patches 当前签名
    public int BuiltHash;     // cache 中已构建好的签名
}

// 攻击者身上的 patches buffer
public struct PipelinePatch : IBufferElementData
{
    public int pipelineId;
    public int id;
    public PipelinePatchType patchType;
    public DamageStepType damageType;
    public float value;
    public int priority;
    public FixedString32Bytes source;
    public DamageType supportedTypes;
}

// ============ Pipeline 数据 ============
public enum DamageStepType 
{
    BlendPlayerAttack = 0,
    BaseDamage = 1,
    Crit = 2, 
    Armor = 3, 
    Multiply = 4 
}

public enum PipelinePatchType { AddStep, RemoveStep, ModifyStep }

public struct DamageStep
{
    public int id;
    public DamageStepType type;
    public float value;
    public int priority;
    public DamageType supportedTypes;
}

// Blob：只读、Burst 友好、零 GC
public struct DamagePipelineBlob
{
    public BlobArray<DamageStep> steps;
}

// ============ Cache Singleton ============
public struct PipelineCache : IComponentData
{
    // key = patches hash (combined with basePipelineId)
    // value = 构建好的 pipeline blob
    public NativeHashMap<int, BlobAssetReference<DamagePipelineBlob>> Map;
}