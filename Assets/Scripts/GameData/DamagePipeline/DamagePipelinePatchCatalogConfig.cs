using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName ="GameData/Damage Pipeline/Damage Pipeline Patch Catalog",fileName = "DamagePipelinePatchCatalog")]
public class DamagePipelinePatchCatalogConfig : ScriptableObject
{
    public DamagePipelinePatchConfig[] patches;

    public bool TryGetById(int patchId, out DamagePipelinePatchConfig config)
    {
        if (patches != null)
        {
            for (int i = 0; i < patches.Length; i++)
            {
                var patch = patches[i];
                if (patch != null && patch.patchId == patchId)
                {
                    config = patch;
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
        if (patches == null)
        {
            return;
        }

        var ids = new HashSet<int>();

        foreach (var item in patches)
        {
            if (item == null)
            {
                continue;
            }

            if (ids.Contains(item.patchId))
            {
                Debug.LogError($"Same PipelinePatch patchId: {item.patchId}", this);
            }

            ids.Add(item.patchId);
        }
    }
#endif
}
