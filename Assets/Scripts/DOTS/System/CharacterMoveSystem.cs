using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

[BurstCompile]
public partial struct CharacterMoveJob : IJobEntity
{
    void Execute(ref PhysicsVelocity velocity, ref FacingDirectionOverride facingDirection, in CharacterMoveDirection direction, in AttributeVector vec, in ControlStateVector controlState)
    {
        if (controlState.Vector[(int)ControlStateType.DisableMove])
        {
            velocity.Linear = float3.zero;
            return;
        }
        float2 speed = vec.Current[(int)AttributeType.MoveSpeed];
        var moveStep2d = direction.Value * speed;
        velocity.Linear = new float3(moveStep2d, 0f);

        facingDirection.Value = math.clamp(facingDirection.Value + math.sign(moveStep2d.x) * 2, -1, 1);
    }
}

[BurstCompile]
[UpdateAfter(typeof(BuffStateSystem))]
public partial struct CharacterMoveSystem : ISystem
{
    private EntityQuery moveWithoutPlayerQuery;
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        moveWithoutPlayerQuery = SystemAPI.QueryBuilder()
            .WithAll<PhysicsVelocity, FacingDirectionOverride, CharacterMoveDirection, AttributeVector, ControlStateVector>()
            .WithNone<PlayerTag>()
            .Build();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        state.Dependency = new CharacterMoveJob().ScheduleParallel(moveWithoutPlayerQuery, state.Dependency);
    }
}
