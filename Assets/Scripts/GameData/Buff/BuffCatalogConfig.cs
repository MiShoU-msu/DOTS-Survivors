using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Buff/Buff Catalog", fileName = "BuffCatalog")]
public class BuffCatalogConfig : ScriptableObject
{
    public BuffConfig[] buffs;

    public bool TryGetById(int buffId, out BuffConfig config)
    {
        if (buffs != null)
        {
            for (int i = 0; i < buffs.Length; i++)
            {
                var item = buffs[i];
                if (item != null && item.buffId == buffId)
                {
                    config = item;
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
        if (buffs == null)
        {
            return;
        }

        var ids = new HashSet<int>();

        foreach (var item in buffs)
        {
            if (item == null)
            {
                continue;
            }

            if (ids.Contains(item.buffId))
            {
                Debug.LogError($"Same Buff buffId: {item.buffId}", this);
            }

            ids.Add(item.buffId);
        }
    }
#endif
}
