using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Damage Pipeline/Damage Pipeline Catalog", fileName = "DamagePipelineCatalog")]
public class DamagePipelineCatalogConfig : ScriptableObject
{
    public DamagePipelineConfig[] pipelines;

    public bool TryGetById(int pipelineId,out DamagePipelineConfig config)
    {
        if (pipelines != null)
        {
            for(int i=0;i<pipelines.Length;i++)
            {
                var cfg = pipelines[i];
                if(cfg!=null&&cfg.pipelineId == pipelineId)
                {
                    config = cfg;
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
        if(pipelines == null) return;

        var ids = new HashSet<int>();

        foreach (var item in pipelines)
        {
            if (item == null) continue;

            if (ids.Contains(item.pipelineId))
            {
                Debug.LogError($"Same DamagePipeline PipelineId: {item.pipelineId}", this);
            }
            ids.Add(item.pipelineId);
        }
    }
#endif
}
