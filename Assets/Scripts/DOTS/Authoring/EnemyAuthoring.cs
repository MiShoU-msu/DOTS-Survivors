using System.Collections;
using System.Collections.Generic;
using PipelineUtility;
using Unity.Entities;
using UnityEngine;

[RequireComponent(typeof(CharacterAuthoring))]
public class EnemyAuthoring : MonoBehaviour
{
    public GameObject GemPrefab;
    public int pipelineId;
    public int[] patchIds;
    public class Baker : Baker<EnemyAuthoring>
    {
        public override void Bake(EnemyAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<EnemyTag>(entity);
            AddBuffer<EnemyCategoryRef>(entity);
            AddComponent<EnemyCooldownExpirationTimestamp>(entity);
            SetComponentEnabled<EnemyCooldownExpirationTimestamp>(entity, false);
            AddComponent(entity, new GemPrefab
            {
                Value = GetEntity(authoring.GemPrefab, TransformUsageFlags.Dynamic)
            });

            #region DamagePipeline
            #region Patch
            AddBuffer<PipelinePatch>(entity);
            AddComponent<DamagePipelinePatchAppliedVersion>(entity);
            var patchBuffer = AddBuffer<DamagePipelinePatchConfigRef>(entity);

            if(authoring.patchIds != null && authoring.patchIds.Length > 0)
            {
                for(int i = 0; i < authoring.patchIds.Length; i++)
                {
                    patchBuffer.Add(new DamagePipelinePatchConfigRef
                    {
                        patchId = authoring.patchIds[i]
                    });
                }
            }
            #endregion
            AddBuffer<DamageRequest>(entity);
            AddComponent<AttackerPipelineState>(entity);
            AddComponent<DamagePipelineAppliedVersion>(entity);

            AddComponent(entity, new DamagePipelineConfigRef
            {
                pipelineId = authoring.pipelineId
            });

            AddComponent<BasePipelineRef>(entity, new BasePipelineRef
            {
                pipelineId = authoring.pipelineId
            });
            #endregion
        }
    }
}
