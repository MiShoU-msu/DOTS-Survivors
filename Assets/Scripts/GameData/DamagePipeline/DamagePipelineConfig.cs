using System;
using System.Collections;
using System.Collections.Generic;
using PipelineUtility;
using Unity.Entities;
using UnityEngine;

public static class DamageTypeConfigUtility
{
    public static DamageType ToMask(DamageType[] types, DamageType fallback)
    {
        if (types == null || types.Length == 0) return fallback;

        DamageType result = DamageType.None;

        for (int i = 0; i < types.Length; i++) result |= types[i];

        return result == DamageType.None ? fallback : result;
    }
}

[Serializable]
public class DamageStepConfig
{
    public int id;
    public DamageStepType type;
    public float value;
    public int priority;

    [Header("Damage Type Filter")]
    public DamageType[] supportedTypes = { DamageType.AllDamage };
}

[CreateAssetMenu(menuName = "GameData/Damage Pipeline/Damage Pipeline", fileName = "DamagePipeline_")]
public class DamagePipelineConfig : ScriptableObject
{
    [Header("Identity")]
    public int pipelineId;
    public string key;

    [Header("Steps")]
    public DamageStepConfig[] steps;

    public BlobAssetReference<DamagePipelineBlob> BuildBlob()
    {
        var runtimeSteps = new List<DamageStep>();

        if (steps != null)
        {
            for (int i = 0; i < steps.Length; i++)
            {
                var step = steps[i];
                if (step == null) continue;

                runtimeSteps.Add(new DamageStep
                {
                    id = step.id,
                    type = step.type,
                    value = step.value,
                    priority = step.priority,
                    supportedTypes = DamageTypeConfigUtility.ToMask(step.supportedTypes, DamageType.AllDamage)
                });
            }
        }

        runtimeSteps.Sort((a, b) =>
        {
            int priorityCompare = a.priority.CompareTo(b.priority);
            return priorityCompare != 0 ? priorityCompare : a.id.CompareTo(b.id);
        });

        return PipelineRuntimeUtility.BuildPipeline(runtimeSteps.ToArray());
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(key))
        {
            key = name;
        }

        if (steps == null) return;

        var ids = new HashSet<int>();

        foreach (var step in steps)
        {
            if (step == null) continue;

            if (ids.Contains(step.id))
            {
                Debug.LogError($"Same DamageStep Id: {step.id}, PipelineId: {pipelineId}", this);
            }
            ids.Add(step.id);

            if (step.supportedTypes == null || step.supportedTypes.Length == 0)
            {
                step.supportedTypes = new[] { DamageType.AllDamage };
            }
        }
    }
#endif
}
