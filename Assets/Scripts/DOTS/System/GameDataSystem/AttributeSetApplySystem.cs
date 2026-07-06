using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

[UpdateInGroup(typeof(InitializationSystemGroup))]
[UpdateAfter(typeof(WeaponApplySystem))]
public partial class AttributeSetApplySystem : SystemBase
{
    protected override void OnCreate()
    {
        RequireForUpdate<AttributeSetDatabaseReady>();
    }

    protected override void OnUpdate()
    {
        if (!AttributeSetRuntimeStore.IsReady)
        {
            return;
        }

        int version = AttributeSetRuntimeStore.Version;
        var em = EntityManager;

        Entities
            .ForEach((Entity entity, in AttributeSetRef attributeSetRef) =>
        {
            if (em.HasComponent<AttributeSetAppliedVersion>(entity))
            {
                var applied = em.GetComponentData<AttributeSetAppliedVersion>(entity);
                if(applied.Version == version)
                {
                    return;
                }
            }

            if(!AttributeSetRuntimeStore.TryGetById(attributeSetRef.id,out var config))
            {
                Debug.LogError($"AttributeSet not found. Id: {attributeSetRef.id}, Entity: {entity}");
                return;
            }

            var vector = config.ToAttributeVector();
            if (em.HasComponent<AttributeVector>(entity))
            {
                em.SetComponentData(entity, vector);
            }
            else
            {
                em.AddComponentData(entity, vector);
            }

            if (!em.HasBuffer<AttributeModifier>(entity))
            {
                em.AddBuffer<AttributeModifier>(entity);
            }

            if (em.HasComponent<Health>(entity))
            {
                var health = em.GetComponentData<Health>(entity);
                health.Value = math.clamp(health.Value, 0f, config.MaxHP);

                if(health.Value <= 0f)
                {
                    health.Value = config.MaxHP;
                }

                em.SetComponentData<Health>(entity, health);
            }

            if (em.HasComponent<AttributeSetAppliedVersion>(entity))
            {
                em.SetComponentData(entity, new AttributeSetAppliedVersion
                {
                    Version = version
                });
            }
            else
            {
                em.AddComponentData(entity, new AttributeSetAppliedVersion
                {
                    Version = version
                });
            }
        })
            .WithoutBurst()
            .WithStructuralChanges()
            .Run();
    }
}