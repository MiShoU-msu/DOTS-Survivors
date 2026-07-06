using Unity.Collections;
using Unity.Entities;
using Random = Unity.Mathematics.Random;

public struct EnemyData : IBufferElementData
{
    public int id;
    public FixedList64Bytes<EnemyCategory> categories;
    public Entity EnemyPrefab;
    public DamageType damageType;

    public float spawnInterval;
    public double nextReadyTime;

    public int spawnCount;
    public float spawnDistance;

    public Random random;
}

public struct EnemySpawnerData : IComponentData
{
    public uint RandomSeed;
}

public struct EnemyGlobalTag : IComponentData { }
