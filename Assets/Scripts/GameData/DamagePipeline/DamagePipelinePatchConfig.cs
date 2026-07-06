using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Damage Pipeline/Damage Pipeline Patch",fileName = "DamagePipelinePatch_")]
public class DamagePipelinePatchConfig : ScriptableObject
{
    [Header("Identity")]
    public int patchId;
    public string key;

    [Header("Target")]
    public int pipelineId;

    [Header("Patch")]
    public PipelinePatchType patchType;
    public DamageStepType damageType;
    public float value;
    public int priority;
    public DamageType[] supportedTypes = { DamageType.AllDamage };

    [Header("Runtime")]
    public string source = "Config";

    public PipelinePatch ToRuntimePatch()
    {
        return new PipelinePatch
        {
            pipelineId = pipelineId,
            id = patchId,
            patchType = patchType,
            damageType = damageType,
            value = value,
            priority = priority,
            source = new FixedString32Bytes(source),
            supportedTypes = DamageTypeConfigUtility.ToMask(supportedTypes, DamageType.AllDamage)
        };
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(key))
        {
            key = name;
        }

        if (supportedTypes == null || supportedTypes.Length == 0)
        {
            supportedTypes = new[] { DamageType.AllDamage };
        }
    }
#endif
}
