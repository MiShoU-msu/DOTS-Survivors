using UnityEngine;

public static class GameEventType
{
    public const string GemCountChangedEvent = "ECSGemCountChanged";
    public const string PlayerDeadEvent = "ECSPlayerDead";
}

public class ECSModelBridge : Singleton<ECSModelBridge>
{
    private ECSModelBridge() { }
    public void SendCommand(ECSCommand cmd)
    {
        ECSCommandBuffer.Instance.Enqueue(cmd);
    }

    public void DispatchGameEvent(string eventName, params object[] args)
    {
        var luaManager = LuaManager.Instance;
        if (luaManager == null || !luaManager.IsInitialized)
        {
            return;
        }
        luaManager.DispatchGameEvent(eventName, args);
    }
}
