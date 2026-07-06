using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public class EnemySpawnerAuthoring : MonoBehaviour
{
    public uint RandomSeed;
    public int[] enemies;
    public class Baker : Baker<EnemySpawnerAuthoring>
    {
        public override void Bake(EnemySpawnerAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new EnemySpawnerData
            {
                RandomSeed = authoring.RandomSeed
            });

            AddComponent<EnemyAppliedVersion>(entity);
            AddBuffer<EnemyData>(entity);

            var enemyConfigRefs = AddBuffer<EnemyConfigRef>(entity);

            if (authoring.enemies != null && authoring.enemies.Length > 0)
            {
                for (int i = 0; i < authoring.enemies.Length; i++)
                {
                    enemyConfigRefs.Add(new EnemyConfigRef
                    {
                        id = authoring.enemies[i]
                    });
                }
            }
        }
    }
}
