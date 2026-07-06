using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Entities.UniversalDelegates;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using Unity.Collections;

public class ECSCommandFactory : Singleton<ECSCommandFactory>
{
    private ECSCommandFactory() { }
    public ECSCommand SetEntityPosition(Entity entity)
    {
        return new ECSCommand
        {
            commands = ctx =>
            {

                var em = ctx.entityManager;
                if (em.Exists(entity))
                {
                    Debug.Log("Found Player");
                    var pos = em.GetComponentData<LocalTransform>(entity);
                    pos.Position = new float3(0, 0, 0);
                    em.SetComponentData(entity, pos);
                }
            }
        };
    }
    public ECSCommand ApplyBuff(Entity target, Entity source, int buffId, int stack = 1)
    {
        Debug.Log(target);
        Debug.Log(source);
        Debug.Log(buffId);
        Debug.Log(stack);
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;
                if (em.HasBuffer<ApplyBuffRequest>(target))
                {
                    var buffer = em.GetBuffer<ApplyBuffRequest>(target);
                    buffer.Add(new ApplyBuffRequest
                    {
                        BuffId = buffId,
                        Stack = stack,
                        Source = source
                    });
                }
            }
        };
    }
    public ECSCommand UnlockWeapon(Entity player, int weaponId)
    {
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;
                if (em.Exists(player))
                {
                    if (!WeaponRuntimeStore.TryGetById(weaponId, out var config)) return;

                    var weapons = em.GetBuffer<WeaponData>(player);

                    for (int i = 0; i < weapons.Length; i++)
                    {
                        if (weaponId == weapons[i].id) return;
                    }

                    var buffer = em.GetBuffer<WeaponConfigRef>(player);

                    buffer.Add(new WeaponConfigRef
                    {
                        id = weaponId
                    });
                }
            }
        };
    }
    public ECSCommand UnlockEnemy(Entity enemySpawner, int enemyId)
    {
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;
                if (em.Exists(enemySpawner))
                {
                    if (!EnemyRuntimeStore.TryGetById(enemyId, out var config)) return;

                    var enemies = em.GetBuffer<EnemyData>(enemySpawner);

                    for (int i = 0; i < enemies.Length; i++)
                    {
                        if (enemyId == enemies[i].id) return;
                    }
                    using var query = em.CreateEntityQuery(typeof(EnemyPrefabRegistryTag), typeof(EnemyPrefabEntry));

                    if (query.IsEmpty) return;

                    var registry = query.GetSingletonEntity();
                    var entries = em.GetBuffer<EnemyPrefabEntry>(registry);

                    var prefab = Entity.Null;

                    var spawnerData = em.GetComponentData<EnemySpawnerData>(enemySpawner);

                    var randomSeed = spawnerData.RandomSeed;

                    for (int i = 0; i < entries.Length; i++)
                    {
                        if (entries[i].enemyId == enemyId)
                        {
                            prefab = entries[i].prefab;
                            randomSeed += (uint)(i + 1) * 9973u;
                            break;
                        }
                    }

                    if (prefab == Entity.Null) return;

                    enemies.Add(config.ToData(prefab, randomSeed));
                }
            }
        };
    }
    public ECSCommand ApplyEnemyCategoryBuff(EnemyCategory category, int buffId, int stack = 1)
    {
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;

                using var query = em.CreateEntityQuery(typeof(EnemyCategoryTag), typeof(EnemyCategoryRef), typeof(ApplyBuffRequest));

                using var entities = query.ToEntityArray(Allocator.Temp);

                for (int i = 0; i < entities.Length; i++)
                {
                    var entity = entities[i];
                    var categories = em.GetBuffer<EnemyCategoryRef>(entity);

                    bool matched = false;
                    for (int j = 0; j < categories.Length; j++)
                    {
                        if (categories[j].Value == category)
                        {
                            matched = true;
                            break;
                        }
                    }

                    if (!matched)
                        continue;

                    var buffer = em.GetBuffer<ApplyBuffRequest>(entity);
                    buffer.Add(new ApplyBuffRequest
                    {
                        BuffId = buffId,
                        Stack = stack,
                        Source = Entity.Null
                    });

                    return;
                }

                Debug.LogWarning($"EnemyCategory entity not found. category: {category}");
            }
        };
    }
    public ECSCommand ApplyEnemyGlobalBuff(int buffId, int stack = 1)
    {
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;

                using var query = em.CreateEntityQuery(typeof(EnemyGlobalTag), typeof(ApplyBuffRequest));

                if (query.IsEmpty)
                {
                    Debug.LogWarning("EnemyGlobal entity not found.");
                    return;
                }

                var entity = query.GetSingletonEntity();
                var buffer = em.GetBuffer<ApplyBuffRequest>(entity);

                buffer.Add(new ApplyBuffRequest
                {
                    BuffId = buffId,
                    Stack = stack,
                    Source = Entity.Null
                });
            }
        };
    }
    #region ClearEnemyState
    public ECSCommand ClearEnemySharedBuffState()
    {
        return new ECSCommand
        {
            commands = ctx =>
            {
                var em = ctx.entityManager;

                ClearEnemyGlobalBuffState(em);
                ClearEnemyCategoryBuffState(em);
            }
        };
    }

    private void ClearEnemyGlobalBuffState(EntityManager em)
    {
        using var query = em.CreateEntityQuery(typeof(EnemyGlobalTag));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            ClearSharedBuffBuffers(em, entities[i]);
        }
    }

    private void ClearEnemyCategoryBuffState(EntityManager em)
    {
        using var query = em.CreateEntityQuery(typeof(EnemyCategoryTag));
        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            ClearSharedBuffBuffers(em, entities[i]);
        }
    }

    private void ClearSharedBuffBuffers(EntityManager em, Entity entity)
    {
        if (em.HasBuffer<ApplyBuffRequest>(entity))
            em.GetBuffer<ApplyBuffRequest>(entity).Clear();

        if (em.HasBuffer<BuffInstance>(entity))
            em.GetBuffer<BuffInstance>(entity).Clear();

        if (em.HasBuffer<AttributeModifier>(entity))
            em.GetBuffer<AttributeModifier>(entity).Clear();
    }
    #endregion
}
