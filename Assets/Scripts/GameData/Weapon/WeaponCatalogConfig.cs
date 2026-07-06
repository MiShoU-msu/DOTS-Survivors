using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Progress;

[CreateAssetMenu(menuName = "GameData/Weapon/Weapon Config Catalog", fileName = "WeaponConfigCatalog")]
public class WeaponCatalogConfig : ScriptableObject
{
    public WeaponConfig[] weapons;

    public bool TryGetById(int id, out WeaponConfig config)
    {
        if (weapons != null)
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                var weapon = weapons[i];

                if (weapon != null && weapon.id == id)
                {
                    config = weapon;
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
        if (weapons == null) return;

        var ids = new HashSet<int>();

        for (int i = 0; i < weapons.Length; i++)
        {
            var weapon = weapons[i];

            if (weapon == null) continue;

            if (ids.Contains(weapon.id))
            {
                Debug.LogError($"Same Weapon Id: {weapon.id}", this);
            }
            ids.Add(weapon.id);
        }
    }
#endif
}
