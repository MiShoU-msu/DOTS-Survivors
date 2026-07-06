using System.Collections;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

public struct GemCollectCount : IComponentData
{
    public int Value;
}
public struct UpdateGemUIFlag : IComponentData, IEnableableComponent { }
