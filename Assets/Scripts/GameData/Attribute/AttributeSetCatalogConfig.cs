using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Progress;

[CreateAssetMenu(menuName = "GameData/Attribute/Attribute Set Catalog", fileName = "AttributeSetCatalog")]
public class AttributeSetCatalogConfig : ScriptableObject
{
    public AttributeSetConfig[] AttributeSets;

    public bool TryGetById(int id,out AttributeSetConfig config)
    {
        if (AttributeSets != null)
        {
            for(int i=0;i<AttributeSets.Length;i++)
            {
                var set = AttributeSets[i];
                if(set!=null &&set.id == id)
                {
                    config = set;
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
        var ids = new HashSet<int>();

        if (AttributeSets == null) return;

        foreach(var set in AttributeSets)
        {
            if(set == null) continue;

            if (ids.Contains(set.id))
            {
                Debug.LogError($"Same AttributeSet Id: {set.id}", this);
            }
            ids.Add(set.id);
        }
    }
#endif
}
