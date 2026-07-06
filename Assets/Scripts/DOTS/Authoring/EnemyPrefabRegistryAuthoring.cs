using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public class EnemyPrefabRegistryAuthoring : MonoBehaviour
{
    [Serializable]
    public struct EnemyPrefabBinding
    {
        public int enemyId;
        public GameObject prefab;
    }
    public EnemyPrefabBinding[] enemies;
    public class Baker : Baker<EnemyPrefabRegistryAuthoring>
    {
        public override void Bake(EnemyPrefabRegistryAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.None);
            AddComponent<EnemyPrefabRegistryTag>(entity);

            var buffer = AddBuffer<EnemyPrefabEntry>(entity);

            if (authoring.enemies == null || authoring.enemies.Length == 0) return;

            foreach (var enemy in authoring.enemies)
            {
                if (enemy.prefab == null) continue;

                buffer.Add(new EnemyPrefabEntry
                {
                    enemyId = enemy.enemyId,
                    prefab = GetEntity(enemy.prefab, TransformUsageFlags.Dynamic)
                });
            }
        }
    }
}
