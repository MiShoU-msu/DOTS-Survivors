using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering;

[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class WeaponApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<WeaponDatabaseReady>();
    }
    protected override void OnUpdate()
    {
        if (!WeaponRuntimeStore.IsReady) return;

        int version = WeaponRuntimeStore.Version;
        var em = EntityManager;

        using var query = em.CreateEntityQuery(typeof(WeaponConfigRef));
        using var players = query.ToEntityArray(Allocator.Temp);

        for (int entityIndex = 0; entityIndex < players.Length; entityIndex++)
        {
            var player = players[entityIndex];

            var weaponRefs = em.GetBuffer<WeaponConfigRef>(player);
            var weaponIds = new int[weaponRefs.Length];

            for (int i = 0; i < weaponRefs.Length; i++)
            {
                weaponIds[i] = weaponRefs[i].id;
            }

            if (em.HasComponent<WeaponAppliedVersion>(player))
            {
                var applied = em.GetComponentData<WeaponAppliedVersion>(player);
                if (applied.Version == version &&
                    applied.AppliedWeaponCount == weaponIds.Length &&
                    HasAllRuntimeWeapons(em, player, weaponIds))
                {
                    continue;
                }
            }

            if (!em.HasBuffer<WeaponData>(player))
            {
                em.AddBuffer<WeaponData>(player);
            }

            for (int i = 0; i < weaponIds.Length; i++)
            {
                int weaponId = weaponIds[i];

                if (HasRuntimeWeapon(em, player, weaponId))
                    continue;

                if (!WeaponRuntimeStore.TryGetById(weaponId, out var weapon))
                {
                    Debug.LogError($"Weapon not found. weaponId: {weaponId}, Entity: {player}");
                    continue;
                }

                var attackPrefab = GetWeaponPrefabEntity(em, weaponId);

                if (attackPrefab == Entity.Null)
                {
                    Debug.LogError($"Weapon prefab entity not found. weaponId: {weaponId}, Entity: {player}");
                    continue;
                }

                var weaponEntity = CreateWeaponEntity(em, player, weapon);

                var runtimeWeapons = em.GetBuffer<WeaponData>(player);
                runtimeWeapons.Add(weapon.ToData(attackPrefab, weaponEntity));
            }

            if (em.HasComponent<WeaponAppliedVersion>(player))
            {
                em.SetComponentData(player, new WeaponAppliedVersion
                {
                    Version = version,
                    AppliedWeaponCount = weaponIds.Length
                });
            }
            else
            {
                em.AddComponentData(player, new WeaponAppliedVersion
                {
                    Version = version,
                    AppliedWeaponCount = weaponIds.Length
                });
            }
        }
    }
    private bool HasRuntimeWeapon(EntityManager em, Entity player, int weaponId)
    {
        if (!em.HasBuffer<WeaponData>(player)) return false;

        var runtimeWeapons = em.GetBuffer<WeaponData>(player);

        for (int i = 0; i < runtimeWeapons.Length; i++)
        {
            if (runtimeWeapons[i].id == weaponId)
            {
                return true;
            }
        }
        return false;
    }
    private bool HasAllRuntimeWeapons(EntityManager em, Entity player, int[] weaponIds)
    {
        for (int i = 0; i < weaponIds.Length; i++)
        {
            if (!HasRuntimeWeapon(em, player, weaponIds[i]))
                return false;
        }

        return true;
    }
    private Entity GetWeaponPrefabEntity(EntityManager em, int weaponId)
    {
        using var query = em.CreateEntityQuery(typeof(WeaponPrefabRegistryTag), typeof(WeaponPrefabEntry));

        if (query.IsEmpty)
        {
            return Entity.Null;
        }

        var registry = query.GetSingletonEntity();
        var entries = em.GetBuffer<WeaponPrefabEntry>(registry);

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].weaponId == weaponId)
            {
                return entries[i].prefab;
            }
        }
        return Entity.Null;
    }
    private Entity CreateWeaponEntity(EntityManager em, Entity owner, WeaponConfig weapon)
    {
        var entity = em.CreateEntity();

        em.AddComponent<DestroyEntityFlag>(entity);
        em.SetComponentEnabled<DestroyEntityFlag>(entity, false);

        em.AddComponent<WeaponTag>(entity);
        em.AddComponentData<WeaponOwner>(entity, new WeaponOwner
        {
            Value = owner
        });

        #region DamagePipeline
        #region Patch
        em.AddBuffer<PipelinePatch>(entity);
        em.AddComponent<DamagePipelinePatchAppliedVersion>(entity);
        var patchBuffer = em.AddBuffer<DamagePipelinePatchConfigRef>(entity);

        if (weapon.patchIds != null && weapon.patchIds.Length > 0)
        {
            for (int i = 0; i < weapon.patchIds.Length; i++)
            {
                patchBuffer.Add(new DamagePipelinePatchConfigRef
                {
                    patchId = weapon.patchIds[i]
                });
            }
        }
        #endregion
        em.AddBuffer<DamageRequest>(entity);
        em.AddComponent<AttackerPipelineState>(entity);
        em.AddComponent<DamagePipelineAppliedVersion>(entity);

        em.AddComponentData<DamagePipelineConfigRef>(entity, new DamagePipelineConfigRef
        {
            pipelineId = weapon.pipelineId
        });

        em.AddComponentData<BasePipelineRef>(entity, new BasePipelineRef
        {
            pipelineId = weapon.pipelineId
        });
        #endregion
        #region Attribute
        em.AddComponentData(entity, new AttributeSetRef
        {
            id = weapon.AttributeSetId
        });

        var buffer = em.AddBuffer<AttributeModifier>(entity);
        em.AddComponent<AttributeSetAppliedVersion>(entity);
        #endregion
        #region Buff
        em.AddBuffer<ApplyBuffRequest>(entity);
        em.AddBuffer<BuffInstance>(entity);

        em.AddBuffer<OnHitTriggerEvent>(entity);
        em.AddBuffer<OnDamagedTriggerEvent>(entity);
        em.AddBuffer<OnKillTriggerEvent>(entity);
        em.AddBuffer<OnBuffApplyTriggerEvent>(entity);
        em.AddBuffer<OnBuffExpireTriggerEvent>(entity);
        #endregion

        return entity;
    }
}
