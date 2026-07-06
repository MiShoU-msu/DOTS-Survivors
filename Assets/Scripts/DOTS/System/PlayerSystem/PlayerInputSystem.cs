using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public partial class PlayerInputSystem : SystemBase
{
    private SurvivorsInput _input;
    protected override void OnCreate()
    {
        _input = new SurvivorsInput();
        _input.Enable();
    }
    protected override void OnUpdate()
    {
        float2 currentInput = _input.Player.Move.ReadValue<Vector2>();
        foreach(var direction in SystemAPI.Query<RefRW<CharacterMoveDirection>>().WithAll<PlayerTag>())
        {
            direction.ValueRW.Value = currentInput;
        }
    }
}
