using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

[BurstCompile]
[UpdateInGroup(typeof(InitializationSystemGroup))]
partial struct EnemyCategoryInitSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        var em = state.EntityManager;

        for (int i = 0; i < (int)EnemyCategory.Count; i++)
        {
            var category = (EnemyCategory)i;

            if (HasCategoryEntity(em, category)) continue;

            var entity = em.CreateEntity(typeof(EnemyCategoryTag));

            var categoryBuffer = em.AddBuffer<EnemyCategoryRef>(entity);
            categoryBuffer.Add(new EnemyCategoryRef
            {
                Value = category
            });

            em.AddBuffer<ApplyBuffRequest>(entity);
            em.AddBuffer<BuffInstance>(entity);
            em.AddBuffer<AttributeModifier>(entity);
        }

        state.Enabled = false;
    }
    private bool HasCategoryEntity(EntityManager em, EnemyCategory category)
    {
        using var query = em.CreateEntityQuery(typeof(EnemyCategoryTag), typeof(EnemyCategoryRef));

        using var entities = query.ToEntityArray(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            var categories = em.GetBuffer<EnemyCategoryRef>(entities[i]);

            for (int j = 0; j < categories.Length; j++)
            {
                if (categories[j].Value == category) return true;
            }
        }
        return false;
    }
}
