using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Enemy/Enemy Catalog Config", fileName = "EnemyConfigCatalog")]
public class EnemyCatalogConfig : ScriptableObject
{
    public EnemyConfig[] enemies;

    public bool TryGetById(int id, out EnemyConfig config)
    {
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];

                if (enemy != null && enemy.id == id)
                {
                    config = enemy;
                    return true;
                }
            }
        }

        config = null;
        return false;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (enemies == null) return;

        var ids = new HashSet<int>();

        for (int i = 0; i < enemies.Length; i++)
        {
            var enemy = enemies[i];

            if (enemy == null) continue;

            if (ids.Contains(enemy.id))
            {
                Debug.LogError($"Same Enemy Id: {enemy.id}", this);
            }
            ids.Add(enemy.id);
        }
    }
#endif
}
