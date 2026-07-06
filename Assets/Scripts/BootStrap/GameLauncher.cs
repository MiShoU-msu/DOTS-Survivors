using UnityEngine;

public class GameLauncher : MonoBehaviour
{
    private async void Awake()
    {
        //Debug.Log("LuaManager Init Start");
        //await LuaManager.Instance.Initialize();
        //Debug.Log("LuaManager Init End");
        //LuaManager.Instance.Require("App/GameApp");
    }

    private void Update()
    {
        var lua = LuaManager.Instance;
        if (lua != null)
        {
            lua.Tick();
        }
    }

    private void OnDestroy()
    {
        var lua = LuaManager.Instance;
        if (lua != null && lua.IsInitialized)
        {
            lua.Dispose();
        }
    }
}