using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public struct EnemyTag : IComponentData 
{
    public DamageType damageType;
}
