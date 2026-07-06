using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public class WeaponProjectileAuthoring : MonoBehaviour
{
    //[Header("Attribute")]
    //public int AttributeSetId;

    //[Header("DamagePipeline")]
    //public int pipelineId;
    //public int[] patchIds;

    public class Baker : Baker<WeaponProjectileAuthoring>
    {
        public override void Bake(WeaponProjectileAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
            AddComponent<BulletTag>(entity);
            AddComponent<BulletExpireTime>(entity);

            //#region DamagePipeline
            //#region Patch
            //AddBuffer<PipelinePatch>(entity);
            //AddComponent<DamagePipelinePatchAppliedVersion>(entity);
            //var patchBuffer = AddBuffer<DamagePipelinePatchConfigRef>(entity);

            //if (authoring.patchIds != null && authoring.patchIds.Length > 0)
            //{
            //    for (int i = 0; i < authoring.patchIds.Length; i++)
            //    {
            //        patchBuffer.Add(new DamagePipelinePatchConfigRef
            //        {
            //            patchId = authoring.patchIds[i]
            //        });
            //    }
            //}
            //#endregion
            //AddBuffer<DamageRequest>(entity);
            //AddComponent<AttackerPipelineState>(entity);
            //AddComponent<DamagePipelineAppliedVersion>(entity);

            //AddComponent<DamagePipelineConfigRef>(entity, new DamagePipelineConfigRef
            //{
            //    pipelineId = authoring.pipelineId
            //});

            //AddComponent<BasePipelineRef>(entity, new BasePipelineRef
            //{
            //    pipelineId = authoring.pipelineId
            //});
            //#endregion
            //#region Attribute
            //AddComponent(entity, new AttributeSetRef
            //{
            //    id = authoring.AttributeSetId
            //});

            //var buffer = AddBuffer<AttributeModifier>(entity);
            //AddComponent<AttributeSetAppliedVersion>(entity);
            //#endregion
            //#region Buff
            //AddBuffer<ApplyBuffRequest>(entity);
            //AddBuffer<BuffInstance>(entity);

            //AddBuffer<OnHitTriggerEvent>(entity);
            //AddBuffer<OnDamagedTriggerEvent>(entity);
            //AddBuffer<OnKillTriggerEvent>(entity);
            //AddBuffer<OnBuffApplyTriggerEvent>(entity);
            //AddBuffer<OnBuffExpireTriggerEvent>(entity);
            //#endregion
        }
    }
}
