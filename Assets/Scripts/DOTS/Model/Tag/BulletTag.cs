using Unity.Entities;

public struct BulletTag : IComponentData
{
    public Entity owner;
    public Entity weapon;
    public DamageType damageType;
}
