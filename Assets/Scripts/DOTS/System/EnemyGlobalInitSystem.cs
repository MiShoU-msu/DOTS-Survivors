using Unity.Burst;
using Unity.Entities;

[BurstCompile]
[UpdateInGroup(typeof(InitializationSystemGroup))]
partial struct EnemyGlobalInitSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        var em = state.EntityManager;

        using var query = em.CreateEntityQuery(typeof(EnemyGlobalTag));

        if (!query.IsEmpty)
        {
            state.Enabled = false;
            return;
        }

        var entity = em.CreateEntity(typeof(EnemyGlobalTag), typeof(ApplyBuffRequest), typeof(BuffInstance), typeof(AttributeModifier));

        state.Enabled = false;
    }
}
