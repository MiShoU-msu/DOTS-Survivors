using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

public enum WeaponAttackPartten : byte
{
    AimCloestEnemy = 0,
    CircleBurst = 1
}
public struct WeaponData : IBufferElementData
{
    public int id;
    public Entity AttackPrefab;
    public Entity WeaponEntity;
    public float cd;
    public double nextReadyTime;
    public float3 DetectionSize;
    public CollisionFilter collisionFilter;
    public WeaponAttackPartten partten;
    public int projectileCount;
    public float spreadAngle;
    public double expireTime;
    public DamageType damageType;
}

public struct WeaponTag : IComponentData { }

public struct WeaponOwner : IComponentData
{
    public Entity Value;
}
