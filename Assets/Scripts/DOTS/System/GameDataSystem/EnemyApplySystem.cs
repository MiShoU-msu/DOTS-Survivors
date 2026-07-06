using Unity.Burst;
using Unity.Entities;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class EnemyApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<EnemyDatabaseReady>();
    }
    protected override void OnUpdate()
    {
        if (!EnemyRuntimeStore.IsReady) return;

        var version = EnemyRuntimeStore.Version;
        var em = EntityManager;

        Entities
            .ForEach((Entity entity, DynamicBuffer<EnemyConfigRef> enemyRefs, in EnemySpawnerData spawnerData) =>
            {
                if (em.HasComponent<EnemyAppliedVersion>(entity))
                {
                    var applied = em.GetComponentData<EnemyAppliedVersion>(entity);

                    if (applied.Version == version) return;
                }

                if (!em.HasBuffer<EnemyData>(entity))
                {
                    em.AddBuffer<EnemyData>(entity);
                }

                var runtimeEnemies = em.GetBuffer<EnemyData>(entity);

                for (int i = 0; i < enemyRefs.Length; i++)
                {
                    var enemyId = enemyRefs[i].id;

                    if (!EnemyRuntimeStore.TryGetById(enemyId, out var enemy))
                    {
                        Debug.LogError($"Enemy not found. enemyId: {enemyId}, Entity: {entity}");
                        continue;
                    }

                    var enemyPrefab = GetEnemyPrefabEntity(em, enemyId);

                    if (enemyPrefab == Entity.Null)
                    {
                        Debug.LogError($"Enemy prefab entity not found. enemyId: {enemyId}, Entity: {entity}");
                        continue;
                    }

                    var randomSeed = spawnerData.RandomSeed + (uint)(i + 1) * 9973u;
                    runtimeEnemies.Add(enemy.ToData(enemyPrefab, randomSeed));
                }

                if (em.HasComponent<EnemyAppliedVersion>(entity))
                {
                    em.SetComponentData(entity, new EnemyAppliedVersion
                    {
                        Version = version
                    });
                }
                else
                {
                    em.AddComponentData(entity, new EnemyAppliedVersion
                    {
                        Version = version
                    });
                }
            })
            .WithoutBurst()
            .WithStructuralChanges()
            .Run();
    }
    private Entity GetEnemyPrefabEntity(EntityManager em, int enemyId)
    {
        using var query = em.CreateEntityQuery(typeof(EnemyPrefabRegistryTag), typeof(EnemyPrefabEntry));

        if (query.IsEmpty)
        {
            return Entity.Null;
        }

        var registry = query.GetSingletonEntity();
        var entries = em.GetBuffer<EnemyPrefabEntry>(registry);

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].enemyId == enemyId)
            {
                return entries[i].prefab;
            }
        }

        return Entity.Null;
    }
}
