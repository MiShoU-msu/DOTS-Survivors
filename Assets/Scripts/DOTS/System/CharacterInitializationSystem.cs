using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

[BurstCompile]
public partial struct CharacterInitializationJob : IJobEntity
{
    void Execute(ref PhysicsMass mass, EnabledRefRW<InitializeCharacterFlag> initialize)
    {
        mass.InverseInertia = float3.zero;
        initialize.ValueRW = false;
    }
}

[BurstCompile]
[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial struct CharacterInitializationSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EndInitializationEntityCommandBufferSystem.Singleton>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        state.Dependency = new CharacterInitializationJob().ScheduleParallel(state.Dependency);
    }
}
