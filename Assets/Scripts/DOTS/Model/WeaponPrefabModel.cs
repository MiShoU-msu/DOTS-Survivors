using Unity.Entities;

public struct WeaponPrefabRegistryTag : IComponentData { }

public struct WeaponPrefabEntry : IBufferElementData
{
    public int weaponId;
    public Entity prefab;
}
