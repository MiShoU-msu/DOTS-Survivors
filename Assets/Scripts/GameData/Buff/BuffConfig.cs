using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

[Serializable]
public class BuffEffectConfig
{
    public BuffEffectType type;

    [Header("AttributeModifier")]
    public AttributeType attribute;
    public ModOp attributeOp;
    public float attributeValue;

    [Header("PipelinePatch")]
    public int pipelineId;
    public int pipelinePatchId;
    public PipelinePatchType patchType;
    public DamageStepType damageStepType;
    public DamageType[] supportedTypes = { DamageType.AllDamage };
    public float pipelineValue;
    public int pipelinePriority;

    [Header("Periodic")]
    public float tickInterval;
    public float tickValue;
    public DamageType EffectDamageType = DamageType.AllDamage;

    [Header("State")]
    public ControlStateType stateType;

    [Header("Trigger")]
    public BuffTriggerPoint triggerPoint;
    public BuffTriggerActionType triggerAction;
    public int triggerBuffId;
    public int listenBuffId;
    public int triggerBuffStack = 1;
    public float triggerValue;
    [Range(0f, 1f)] public float triggerChance = 1f;
    public float triggerCooldown;

    public BuffEffectBlob ToBlob()
    {
        return new BuffEffectBlob
        {
            Type = type,

            Attribute = attribute,
            AttributeOp = attributeOp,
            AttributeValue = attributeValue,

            PipelineId = pipelineId,
            PipelinePatchId = pipelinePatchId,
            PatchType = patchType,
            DamageStepType = damageStepType,
            supportedTypes = DamageTypeConfigUtility.ToMask(supportedTypes, DamageType.AllDamage),
            PipelineValue = pipelineValue,
            PipelinePriority = pipelinePriority,

            TickInterval = tickInterval,
            TickValue = tickValue,
            EffectDamageType = EffectDamageType,

            StateType = stateType,

            TriggerPoint = triggerPoint,
            TriggerAction = triggerAction,
            TriggerBuffId = triggerBuffId,
            ListenBuffId = listenBuffId,
            TriggerBuffStack = triggerBuffStack,
            TriggerValue = triggerValue,
            TriggerChance = triggerChance,
            TriggerCooldown = triggerCooldown
        };
    }
}

[CreateAssetMenu(menuName = "GameData/Buff/Buff", fileName = "Buff_")]
public class BuffConfig : ScriptableObject
{
    [Header("Identity")]
    public int buffId;
    public string key;
    public string buffName;

    [Header("Stack")]
    public float duration = 1f;
    public int maxStack = 1;
    public BuffStackPolicy stackPolicy = BuffStackPolicy.RefreshDuration;

    [Header("Effects")]
    public BuffEffectConfig[] effects;

    public BuffDefinitionBlob ToBlob()
    {
        var blob = new BuffDefinitionBlob
        {
            BuffId = buffId,
            Name = new FixedString64Bytes(string.IsNullOrEmpty(buffName) ? key : buffName),
            Duration = duration,
            MaxStack = maxStack,
            StackPolicy = stackPolicy,
            Effects = new FixedList512Bytes<BuffEffectBlob>()
        };

        if (effects != null)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                var effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                if (blob.Effects.Length >= blob.Effects.Capacity)
                {
                    Debug.LogError($"Buff effects exceed FixedList512 capacity. buffId: {buffId}", this);
                    break;
                }

                blob.Effects.Add(effect.ToBlob());
            }
        }

        return blob;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(key))
        {
            key = name;
        }

        if (string.IsNullOrEmpty(buffName))
        {
            buffName = key;
        }

        duration = Mathf.Max(0f, duration);
        maxStack = Mathf.Max(1, maxStack);

        if (effects == null)
        {
            return;
        }

        foreach (var effect in effects)
        {
            if (effect == null)
            {
                continue;
            }

            effect.triggerChance = Mathf.Clamp01(effect.triggerChance);
            effect.triggerBuffStack = Mathf.Max(1, effect.triggerBuffStack);
            effect.tickInterval = Mathf.Max(0f, effect.tickInterval);
            effect.triggerCooldown = Mathf.Max(0f, effect.triggerCooldown);

            if (effect.supportedTypes == null || effect.supportedTypes.Length == 0)
            {
                effect.supportedTypes = new[] { DamageType.AllDamage };
            }

            if (effect.type == BuffEffectType.PeriodicHeal ||
                effect.triggerAction == BuffTriggerActionType.HealSelf)
            {
                effect.EffectDamageType = DamageType.Heal;
            }
        }
    }
#endif
}