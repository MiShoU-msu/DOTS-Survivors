using System.Collections;
using System.Collections.Generic;
using BuffUtility;
using Unity.Collections;
using Unity.Entities;
using Unity.VisualScripting;
using UnityEngine;

public class CharacterAuthoring : MonoBehaviour
{
    public int AttributeSetId;
    public class Baker : Baker<CharacterAuthoring>
    {
        public override void Bake(CharacterAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.Dynamic);
            #region Move
            AddComponent<CharacterMoveDirection>(entity);
            AddComponent<InitializeCharacterFlag>(entity);
            AddComponent(entity, new FacingDirectionOverride
            {
                Value = 1
            });
            #endregion
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);


            #region Attribute
            AddComponent(entity, new AttributeSetRef
            {
                id = authoring.AttributeSetId
            });

            AddBuffer<AttributeModifier>(entity);
            AddComponent<Health>(entity);
            AddComponent<AttributeSetAppliedVersion>(entity);
            #endregion
            #region Damage
            AddBuffer<DamageApplied>(entity);
            #endregion
            #region Buff
            AddBuffer<ApplyBuffRequest>(entity);
            AddBuffer<BuffInstance>(entity);

            var control = new FixedList128Bytes<bool>();
            for (int i = 0; i < (int)ControlStateType.Count; i++) control.Add(false);
            AddComponent<ControlStateVector>(entity, new ControlStateVector
            {
                Vector = control
            });

            AddBuffer<OnHitTriggerEvent>(entity);
            AddBuffer<OnDamagedTriggerEvent>(entity);
            AddBuffer<OnKillTriggerEvent>(entity);
            AddBuffer<OnBuffApplyTriggerEvent>(entity);
            AddBuffer<OnBuffExpireTriggerEvent>(entity);
            #endregion
        }
    }
}
