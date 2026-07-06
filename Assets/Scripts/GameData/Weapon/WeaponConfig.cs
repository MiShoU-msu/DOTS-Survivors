using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Weapon/Weapon Config", fileName = "Weapon_")]
public class WeaponConfig : ScriptableObject
{
    [Header("Identity")]
    public int id;
    public string key;

    [Header("WeaponData")]
    public float cd = 1f;
    public float DetectionSize = 8f;
    public LayerMask collisionLayerMask;
    public WeaponAttackPartten partten = WeaponAttackPartten.AimCloestEnemy;
    public int projectileCount = 1;
    public float spreadAngle;
    public double expireTime = 100f;

    [Header("Projectile Attribute")]
    public int AttributeSetId;

    [Header("Damage Pipeline")]
    public int pipelineId;
    public int[] patchIds;
    public DamageType damageType = DamageType.Physical;

    public float3 DetectionSizeVector => new float3(DetectionSize);
    public CollisionFilter collisionFilter => new CollisionFilter
    {
        BelongsTo = uint.MaxValue,
        CollidesWith = (uint)collisionLayerMask.value
    };

    public WeaponData ToData(Entity attackPrefab, Entity weaponEntity)
    {
        return new WeaponData
        {
            id = id,
            cd = cd,
            AttackPrefab = attackPrefab,
            WeaponEntity = weaponEntity,
            nextReadyTime = 0f,
            DetectionSize = DetectionSizeVector,
            collisionFilter = collisionFilter,
            partten = partten,
            projectileCount = projectileCount,
            spreadAngle = spreadAngle,
            expireTime = expireTime,
            damageType = damageType
        };
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(key))
        {
            key = name;
        }

        cd = Mathf.Max(cd, 0);
        DetectionSize = Mathf.Max(DetectionSize, 0f);
        projectileCount = Mathf.Max(projectileCount, 1);

        if (damageType == DamageType.None) damageType = DamageType.Physical;
    }
#endif
}
