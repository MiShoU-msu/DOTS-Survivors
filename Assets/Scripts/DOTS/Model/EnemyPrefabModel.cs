using Unity.Entities;

public struct EnemyPrefabRegistryTag : IComponentData { }

public struct EnemyPrefabEntry : IBufferElementData
{
    public int enemyId;
    public Entity prefab;
}
