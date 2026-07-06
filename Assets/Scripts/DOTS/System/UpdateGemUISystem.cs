using System.Collections;
using System.Collections.Generic;
using Unity.Entities;

public partial struct UpdateGemUISystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach(var (gemCount,shouldUpdate) in SystemAPI.Query<GemCollectCount, EnabledRefRW<UpdateGemUIFlag>>())
        {
            ECSModelBridge.Instance.DispatchGameEvent(GameEventType.GemCountChangedEvent, gemCount.Value);
            shouldUpdate.ValueRW = false;
        }
    }
}
