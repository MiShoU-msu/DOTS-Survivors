using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct MoveBulletJob : IJobEntity
{
    [ReadOnly] public ComponentLookup<AttributeVector> AttributeLookup;
    public float deltaTime;
    void Execute(ref LocalTransform transform, in BulletTag tag)
    {
        if (!AttributeLookup.TryGetComponent(tag.weapon, out var vec)) return;

        var moveSpeed = vec.Current[(int)AttributeType.MoveSpeed];
        transform.Position += transform.Right() * moveSpeed * deltaTime;
    }
}

[BurstCompile]
public partial struct MoveBulletSystem : ISystem
{
    private ComponentLookup<AttributeVector> _attributeLookup;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _attributeLookup = SystemAPI.GetComponentLookup<AttributeVector>(true);
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _attributeLookup.Update(ref state);

        var deltaTime = SystemAPI.Time.DeltaTime;

        state.Dependency = new MoveBulletJob
        {
            AttributeLookup = _attributeLookup,
            deltaTime = deltaTime
        }.ScheduleParallel(state.Dependency);
    }
}
