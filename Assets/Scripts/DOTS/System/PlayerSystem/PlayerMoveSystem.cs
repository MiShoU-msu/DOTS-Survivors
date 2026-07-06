using System.Collections;
using System.Collections.Generic;
using BuffUtility;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

[UpdateAfter(typeof(BuffStateSystem))]
public partial struct PlayerMoveSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (animationOverride, velocity, facingDirection, direction, vec,controlState) in SystemAPI.Query<RefRW<AnimationIndexOverride>, RefRW<PhysicsVelocity>, RefRW<FacingDirectionOverride>, CharacterMoveDirection, AttributeVector,ControlStateVector>().WithAll<PlayerTag>())
        {
            if (controlState.Vector[(int)ControlStateType.DisableMove])
            {
                velocity.ValueRW.Linear = float3.zero;
                continue;
            }
            float2 speed = vec.Current[(int)AttributeType.MoveSpeed];
            var moveStep2d = direction.Value * speed;
            velocity.ValueRW.Linear = new float3(moveStep2d, 0f);

            facingDirection.ValueRW.Value = math.clamp(facingDirection.ValueRO.Value + math.sign(moveStep2d.x) * 2, -1, 1);

            var animationType = math.lengthsq(moveStep2d) > float.Epsilon ? PlayerAnimationIndex.Movement : PlayerAnimationIndex.Idle;
            animationOverride.ValueRW.Value = (float)animationType;
        }
    }
}
