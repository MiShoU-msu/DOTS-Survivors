using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public class GemAuthoring : MonoBehaviour
{
    public class Baker : Baker<GemAuthoring>
    {
        public override void Bake(GemAuthoring authoring)
        {
            var entity = this.GetEntity(TransformUsageFlags.Dynamic);
            AddComponent<GemTag>(entity);
            AddComponent<DestroyEntityFlag>(entity);
            SetComponentEnabled<DestroyEntityFlag>(entity, false);
        }
    }
}
