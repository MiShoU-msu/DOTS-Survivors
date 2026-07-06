using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Attribute/Attribute Set", fileName = "AttributeSet_")]
public class AttributeSetConfig : ScriptableObject
{
    [Header("Identity")]
    public int id;
    public string key;

    [Header("Base Attributes")]
    [Min(1f)] public float MaxHP = 10f;//生命值上限
    public float Attack = 1f;//攻击力
    public float MoveSpeed = 3f;//移速
    public float CD = 1f;
    public float Armor = 0f;//护甲
    [Range(0f, 1f)] public float CritRate = 0f;//暴击率
    [Min(0f)] public float CritDamage = 1.5f;//暴击伤害
    [Min(0f)] public float DamageTakenMul = 0f;  // 受伤倍率（脆弱/坚韧）

    public FixedList128Bytes<float> ToFixedList()
    {
        var value = new FixedList128Bytes<float>();

        value.Add(MaxHP);
        value.Add(Attack);
        value.Add(MoveSpeed);
        value.Add(CD);
        value.Add(Armor);
        value.Add(CritRate);
        value.Add(CritDamage);
        value.Add(DamageTakenMul);

        return value;
    }
    public AttributeVector ToAttributeVector()
    {
        var value = ToFixedList();

        return new AttributeVector
        {
            Base = value,
            Current = value
        };
    }
    public float GetValue(AttributeType type)
    {
        switch (type)
        {
            case AttributeType.MaxHP:
                return MaxHP;
            case AttributeType.Attack:
                return Attack;
            case AttributeType.MoveSpeed:
                return MoveSpeed;
            case AttributeType.CD:
                return CD;
            case AttributeType.Armor:
                return Armor;
            case AttributeType.CritRate:
                return CritRate;
            case AttributeType.CritDamage:
                return CritDamage;
            case AttributeType.DamageTakenMul:
                return DamageTakenMul;
            default:
                return 0f;
        }
    }
#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            key = name;
        }

        MaxHP = Mathf.Max(1f, MaxHP);
        CritRate = Mathf.Clamp01(CritRate);
        CritDamage = Mathf.Max(0f, CritDamage);
        DamageTakenMul = Mathf.Max(0f, DamageTakenMul);
    }
#endif
}
