using Unity.Entities;
using Unity.Collections;

public enum AttributeType : byte
{
    MaxHP = 0,//生命值上限
    Attack = 1,//攻击力
    MoveSpeed = 2,//移速
    CD = 3,
    Armor = 4,//护甲
    CritRate = 5,//暴击率
    CritDamage = 6,//暴击伤害
    DamageTakenMul = 7,  // 受伤倍率（脆弱/坚韧）
    Count
}
public struct Health : IComponentData
{
    public float Value;
}
// 挂载到伤害承受者上
public struct AttributeVector : IComponentData
{
    public FixedList128Bytes<float> Base;
    public FixedList128Bytes<float> Current;
}
public enum ModOp : byte
{
    Add,
    Mul,
    Override
}

public struct AttributeModifier : IBufferElementData
{
    public AttributeType Attribute;
    public ModOp Op;
    public float Value;
    public float ExpireTime;//0为永久Modifier
    public FixedString32Bytes Source;
}
