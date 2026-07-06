using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

[BurstCompile]
public partial struct AttributeAggregateJob : IJobEntity
{
    public float now;

    [ReadOnly] public ComponentLookup<EnemyTag> EnemyLookup;
    [ReadOnly] public NativeArray<AttributeModifier> EnemyGlobalModifiers;
    [ReadOnly] public BufferLookup<EnemyCategoryRef> EnemyCategoryLookup;
    [ReadOnly] public NativeParallelMultiHashMap<int, AttributeModifier> EnemyCategoryModifiers;

    [BurstCompile]
    public void Execute(Entity entity, ref AttributeVector attr, ref DynamicBuffer<AttributeModifier> mods)
    {
        FixedList128Bytes<float> add = new FixedList128Bytes<float>();
        FixedList128Bytes<float> mul = new FixedList128Bytes<float>();
        FixedList128Bytes<float> overrideValue = new FixedList128Bytes<float>();
        FixedList128Bytes<bool> hasOverride = new FixedList128Bytes<bool>();

        for (int i = 0; i < (int)AttributeType.Count; i++)
        {
            add.Add(0f);
            mul.Add(1f);
            overrideValue.Add(0f);
            hasOverride.Add(false);
        }

        for (int i = mods.Length - 1; i >= 0; i--)
        {
            if (mods[i].ExpireTime > 0 && mods[i].ExpireTime < now)
            {
                mods.RemoveAt(i);
            }
        }

        if (EnemyLookup.HasComponent(entity))
        {
            ApplyModifiers(EnemyGlobalModifiers, ref add, ref mul, ref overrideValue, ref hasOverride);

            if (EnemyCategoryLookup.HasBuffer(entity))
            {
                var categories = EnemyCategoryLookup[entity];

                for (int i = 0; i < categories.Length; i++)
                {
                    ApplyCategoryModifiers((int)categories[i].Value, ref add, ref mul, ref overrideValue, ref hasOverride);
                }
            }
        }

        ApplyModifiers(mods, ref add, ref mul, ref overrideValue, ref hasOverride);

        for (int i = 0; i < (int)AttributeType.Count; i++)
        {
            attr.Current[i] = (attr.Base[i] + add[i]) * mul[i];

            if (hasOverride[i])
            {
                attr.Current[i] = overrideValue[i];
            }
        }
    }
    private void ApplyCategoryModifiers(
    int category,
    ref FixedList128Bytes<float> add,
    ref FixedList128Bytes<float> mul,
    ref FixedList128Bytes<float> overrideValue,
    ref FixedList128Bytes<bool> hasOverride)
    {
        if (!EnemyCategoryModifiers.TryGetFirstValue(category, out var modifier, out var iterator))
            return;

        do
        {
            ApplyModifier(modifier, ref add, ref mul, ref overrideValue, ref hasOverride);
        }
        while (EnemyCategoryModifiers.TryGetNextValue(out modifier, ref iterator));
    }
    private static void ApplyModifiers(
        DynamicBuffer<AttributeModifier> modifiers,
        ref FixedList128Bytes<float> add,
        ref FixedList128Bytes<float> mul,
        ref FixedList128Bytes<float> overrideValue,
        ref FixedList128Bytes<bool> hasOverride)
    {
        for (int i = 0; i < modifiers.Length; i++)
        {
            ApplyModifier(modifiers[i], ref add, ref mul, ref overrideValue, ref hasOverride);
        }
    }

    private static void ApplyModifiers(
        NativeArray<AttributeModifier> modifiers,
        ref FixedList128Bytes<float> add,
        ref FixedList128Bytes<float> mul,
        ref FixedList128Bytes<float> overrideValue,
        ref FixedList128Bytes<bool> hasOverride)
    {
        for (int i = 0; i < modifiers.Length; i++)
        {
            ApplyModifier(modifiers[i], ref add, ref mul, ref overrideValue, ref hasOverride);
        }
    }

    private static void ApplyModifier(
        AttributeModifier modifier,
        ref FixedList128Bytes<float> add,
        ref FixedList128Bytes<float> mul,
        ref FixedList128Bytes<float> overrideValue,
        ref FixedList128Bytes<bool> hasOverride)
    {
        int idx = (int)modifier.Attribute;

        switch (modifier.Op)
        {
            case ModOp.Add:
                add[idx] += modifier.Value;
                break;
            case ModOp.Mul:
                mul[idx] *= modifier.Value;
                break;
            case ModOp.Override:
                overrideValue[idx] = modifier.Value;
                hasOverride[idx] = true;
                break;
        }
    }
}

[BurstCompile]
[UpdateAfter(typeof(BuffAttributeModifierSystem))]
public partial struct AttributeAggregateSystem : ISystem
{
    private ComponentLookup<EnemyTag> _enemyLookup;
    private BufferLookup<EnemyCategoryRef> _enemyCategoryLookup;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _enemyLookup = state.GetComponentLookup<EnemyTag>(true);
        _enemyCategoryLookup = state.GetBufferLookup<EnemyCategoryRef>(true);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _enemyLookup.Update(ref state);
        _enemyCategoryLookup.Update(ref state);

        var now = (float)SystemAPI.Time.ElapsedTime;
        var globalModifiers = BuildEnemyGlobalModifierArray(ref state, now);
        var categoryModifiers = BuildEnemyCategoryModifierMap(ref state, now);

        state.Dependency = new AttributeAggregateJob
        {
            now = now,
            EnemyLookup = _enemyLookup,
            EnemyGlobalModifiers = globalModifiers,
            EnemyCategoryLookup = _enemyCategoryLookup,
            EnemyCategoryModifiers = categoryModifiers
        }.ScheduleParallel(state.Dependency);

        state.Dependency = globalModifiers.Dispose(state.Dependency);
    }

    private NativeArray<AttributeModifier> BuildEnemyGlobalModifierArray(ref SystemState state, float now)
    {
        if (!SystemAPI.TryGetSingletonEntity<EnemyGlobalTag>(out var globalEntity))
        {
            return new NativeArray<AttributeModifier>(0, Allocator.TempJob);
        }

        if (!SystemAPI.HasBuffer<AttributeModifier>(globalEntity))
        {
            return new NativeArray<AttributeModifier>(0, Allocator.TempJob);
        }

        var buffer = SystemAPI.GetBuffer<AttributeModifier>(globalEntity);

        for (int i = buffer.Length - 1; i >= 0; i--)
        {
            if (buffer[i].ExpireTime > 0 && buffer[i].ExpireTime < now)
            {
                buffer.RemoveAt(i);
            }
        }

        var array = new NativeArray<AttributeModifier>(buffer.Length, Allocator.TempJob);

        for (int i = 0; i < buffer.Length; i++)
        {
            array[i] = buffer[i];
        }

        return array;
    }
    private NativeParallelMultiHashMap<int, AttributeModifier> BuildEnemyCategoryModifierMap(ref SystemState state, float now)
    {
        var em = state.EntityManager;

        using var query = em.CreateEntityQuery(
            typeof(EnemyCategoryTag),
            typeof(EnemyCategoryRef),
            typeof(AttributeModifier)
        );

        using var entities = query.ToEntityArray(Allocator.Temp);

        int validCount = 0;

        for (int entityIndex = 0; entityIndex < entities.Length; entityIndex++)
        {
            var entity = entities[entityIndex];
            var categories = em.GetBuffer<EnemyCategoryRef>(entity);
            var modifiers = em.GetBuffer<AttributeModifier>(entity);

            for (int i = modifiers.Length - 1; i >= 0; i--)
            {
                if (modifiers[i].ExpireTime > 0 && modifiers[i].ExpireTime < now)
                {
                    modifiers.RemoveAt(i);
                }
            }

            validCount += categories.Length * modifiers.Length;
        }

        var map = new NativeParallelMultiHashMap<int, AttributeModifier>(
            validCount == 0 ? 1 : validCount,
            Allocator.TempJob
        );

        for (int entityIndex = 0; entityIndex < entities.Length; entityIndex++)
        {
            var entity = entities[entityIndex];
            var categories = em.GetBuffer<EnemyCategoryRef>(entity);
            var modifiers = em.GetBuffer<AttributeModifier>(entity);

            for (int i = 0; i < categories.Length; i++)
            {
                int key = (int)categories[i].Value;

                for (int j = 0; j < modifiers.Length; j++)
                {
                    map.Add(key, modifiers[j]);
                }
            }
        }

        return map;
    }
}