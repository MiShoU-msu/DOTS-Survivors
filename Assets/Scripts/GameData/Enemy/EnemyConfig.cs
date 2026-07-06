using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

[CreateAssetMenu(menuName = "GameData/Enemy/Enemy Config", fileName = "Enemy_")]
public class EnemyConfig : ScriptableObject
{
    [Header("Identity")]
    public int id;
    public string key;

    [Header("EnemyData")]
    public EnemyCategory[] categories = { EnemyCategory.Normal };
    public float spawnInterval = 1f;
    public int spawnCount = 1;
    public float spawnDistance = 12f;
    public DamageType damageType = DamageType.Physical;

    public EnemyData ToData(Entity enemyPrefab, uint randomSeed)
    {
        var categoryList = new FixedList64Bytes<EnemyCategory>();

        if (categories != null && categories.Length > 0)
        {
            for (int i = 0; i < categories.Length; i++)
            {
                categoryList.Add(categories[i]);
            }
        }

        if (categoryList.Length == 0)
        {
            categoryList.Add(EnemyCategory.Normal);
        }

        return new EnemyData
        {
            id = id,
            categories = categoryList,
            EnemyPrefab = enemyPrefab,
            spawnInterval = spawnInterval,
            nextReadyTime = 0f,
            spawnDistance = spawnDistance,
            spawnCount = spawnCount,
            random = Random.CreateFromIndex(math.max(1u, randomSeed)),
            damageType = damageType
        };
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(key))
        {
            key = name;
        }

        spawnInterval = Mathf.Max(0.01f, spawnInterval);
        spawnCount = Mathf.Max(1, spawnCount);

        spawnDistance = Mathf.Max(0f, spawnDistance);

        if (categories == null || categories.Length == 0)
        {
            categories = new[] { EnemyCategory.Normal };
        }

        for (int i = 0; i < categories.Length; i++)
        {
            if (categories[i] >= EnemyCategory.Count)
                categories[i] = EnemyCategory.Normal;
        }

        var categoriesSet = new HashSet<EnemyCategory>();

        var distinctCategories = new List<EnemyCategory>();

        for (int i = 0; i < categories.Length; i++)
        {
            if (!categoriesSet.Contains(categories[i]))
            {
                distinctCategories.Add(categories[i]);
                categoriesSet.Add(categories[i]);
            }
            else
            {
                for (int j = 0; j < (int)EnemyCategory.Count; j++)
                {
                    if (!categoriesSet.Contains((EnemyCategory)j))
                    {
                        distinctCategories.Add((EnemyCategory)j);
                        categoriesSet.Add((EnemyCategory)j);
                        break;
                    }
                }
            }
        }

        categories = distinctCategories.ToArray();

        if(damageType == DamageType.None) damageType = DamageType.Physical;
    }
#endif
}
