using Unity.Entities;
public struct WeaponConfigRef : IBufferElementData
{
    public int id;
}

public struct WeaponAppliedVersion : IComponentData
{
    public int Version;
    public int AppliedWeaponCount;
}

public struct WeaponDatabaseReady : IComponentData
{
    public int Version;
}
