using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

public enum PlayerAnimationIndex : byte
{
    Movement = 0,
    Idle = 1,

    None = byte.MaxValue
}

public class PlayerAuthoring : MonoBehaviour
{
    public GameObject WorldUIPrefab;
    public int[] weapons;
    public class Baker : Baker<PlayerAuthoring>
    {
        public override void Bake(PlayerAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<PlayerTag>(entity);
            AddComponent<InitializeCameraTargetTag>(entity);
            AddComponent<CameraTarget>(entity);
            AddComponent<AnimationIndexOverride>(entity);

            #region Weapon
            AddComponent<WeaponAppliedVersion>(entity);
            AddBuffer<WeaponData>(entity);
            var weaponConfig = AddBuffer<WeaponConfigRef>(entity);

            if (authoring.weapons != null && authoring.weapons.Length > 0)
            {
                for (int i = 0; i < authoring.weapons.Length; i++)
                {
                    weaponConfig.Add(new WeaponConfigRef
                    {
                        id = authoring.weapons[i]
                    });
                }
            }
            #endregion

            AddComponent<GemCollectCount>(entity);
            AddComponent<UpdateGemUIFlag>(entity);
            AddComponent(entity, new PlayerWorldUIPrefab
            {
                Value = authoring.WorldUIPrefab
            });


        }
    }
}
