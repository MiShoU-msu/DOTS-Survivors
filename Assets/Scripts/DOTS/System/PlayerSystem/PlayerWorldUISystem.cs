using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;

[BurstCompile]
public partial struct PlayerWorldUISystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(state.WorldUpdateAllocator);
        foreach (var (uiPrefab, entity) in SystemAPI.Query<PlayerWorldUIPrefab>().WithNone<PlayerWorldUI>().WithEntityAccess())
        {
            var newWorldUI = Object.Instantiate(uiPrefab.Value.Value);
            ecb.AddComponent(entity, new PlayerWorldUI
            {
                CanvasTransform = newWorldUI.transform,
                HealthBarSlider = newWorldUI.GetComponentInChildren<Slider>()
            });
        }
        foreach (var (transform, worldUI, health, vec) in SystemAPI.Query<LocalToWorld, PlayerWorldUI, Health, AttributeVector>())
        {
            worldUI.CanvasTransform.Value.position = transform.Position;
            var healthValue = 1.0f * health.Value / vec.Current[(int)AttributeType.MaxHP];
            worldUI.HealthBarSlider.Value.value = healthValue;
        }
        foreach (var (worldUI, entity) in SystemAPI.Query<PlayerWorldUI>().WithNone<LocalToWorld>().WithEntityAccess())
        {
            if (worldUI.CanvasTransform.Value != null)
            {
                Object.Destroy(worldUI.CanvasTransform.Value.gameObject);
            }
            ecb.RemoveComponent<PlayerWorldUI>(entity);
        }
        ecb.Playback(state.EntityManager);
    }
}
