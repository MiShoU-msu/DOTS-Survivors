using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Entities;
using Unity.Physics;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;
using Unity.Collections;

[BurstCompile]
public struct CollectGemJob : ITriggerEventsJob
{
    [ReadOnly] public ComponentLookup<GemTag> GemLookUp;
    public ComponentLookup<GemCollectCount> GemCollectedLookUp;
    public ComponentLookup<DestroyEntityFlag> DestroyEntityLookUp;
    public ComponentLookup<UpdateGemUIFlag> UpdateGemUILookUp;
    public void Execute(TriggerEvent triggerEvent)
    {
        Entity playerEntity;
        Entity gemEntity;

        if (GemCollectedLookUp.HasComponent(triggerEvent.EntityA) && GemLookUp.HasComponent(triggerEvent.EntityB))
        {
            playerEntity = triggerEvent.EntityA;
            gemEntity = triggerEvent.EntityB;
        }
        else if (GemCollectedLookUp.HasComponent(triggerEvent.EntityB) && GemLookUp.HasComponent(triggerEvent.EntityA))
        {
            playerEntity = triggerEvent.EntityB;
            gemEntity = triggerEvent.EntityA;
        }
        else
        {
            return;
        }

        var gemCollected = GemCollectedLookUp[playerEntity];
        gemCollected.Value += 1;
        GemCollectedLookUp[playerEntity] = gemCollected;

        UpdateGemUILookUp.SetComponentEnabled(playerEntity, true);

        DestroyEntityLookUp.SetComponentEnabled(gemEntity, true);
    }
}

[BurstCompile]
public partial struct CollectGemSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SimulationSingleton>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var simulationSingleton = SystemAPI.GetSingleton<SimulationSingleton>();
        state.Dependency = new CollectGemJob
        {
            GemCollectedLookUp = SystemAPI.GetComponentLookup<GemCollectCount>(),
            GemLookUp = SystemAPI.GetComponentLookup<GemTag>(true),
            DestroyEntityLookUp = SystemAPI.GetComponentLookup<DestroyEntityFlag>(),
            UpdateGemUILookUp = SystemAPI.GetComponentLookup<UpdateGemUIFlag>()
        }.Schedule(simulationSingleton,state.Dependency);
    }
}
