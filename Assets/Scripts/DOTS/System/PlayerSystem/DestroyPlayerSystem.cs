using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Entities;

[BurstCompile]
public partial struct DestroyPlayerSystem : ISystem
{
    private ComponentLookup<DestroyEntityFlag> _destroyLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

        _destroyLookup = SystemAPI.GetComponentLookup<DestroyEntityFlag>(true);
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _destroyLookup.Update(ref state);

        var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(state.WorldUnmanaged);

        foreach (var (weapons, _, entity) in SystemAPI.Query<DynamicBuffer<WeaponData>, DestroyEntityFlag>().WithAll<PlayerTag>().WithEntityAccess())
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                var weapon = weapons[i].WeaponEntity;

                if (weapon == Entity.Null || !_destroyLookup.HasComponent(weapon)) continue;

                ecb.SetComponentEnabled<DestroyEntityFlag>(weapon, true);
            }

            ECSModelBridge.Instance.DispatchGameEvent(GameEventType.PlayerDeadEvent);
            ecb.DestroyEntity(entity);
        }
    }
}
