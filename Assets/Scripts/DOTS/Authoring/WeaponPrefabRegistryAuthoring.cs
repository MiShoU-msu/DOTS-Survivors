using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public class WeaponPrefabRegistryAuthoring : MonoBehaviour
{
    [Serializable]
    public struct WeaponPrefabBinding
    {
        public int weaponId;
        public GameObject prefab;
    }
    public WeaponPrefabBinding[] weapons;

    public class Baker : Baker<WeaponPrefabRegistryAuthoring>
    {
        public override void Bake(WeaponPrefabRegistryAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent<WeaponPrefabRegistryTag>(entity);

            var buffer = AddBuffer<WeaponPrefabEntry>(entity);

            if (authoring.weapons == null) return;

            foreach(var item in authoring.weapons)
            {
                if (item.prefab == null) continue;

                buffer.Add(new WeaponPrefabEntry
                {
                    weaponId = item.weaponId,
                    prefab = GetEntity(item.prefab, TransformUsageFlags.Dynamic)
                });
            }
        }
    }
}
