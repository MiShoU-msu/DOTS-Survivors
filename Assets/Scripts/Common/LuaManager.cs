using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using XLua;
using System.Threading.Tasks;
using System;

public class LuaManager : SingletonMono<LuaManager>
{
    private LuaEnv luaEnv;
    private readonly Dictionary<string, byte[]> luaCache = new Dictionary<string, byte[]>();
    public bool IsInitialized { get;private set; }
    #region Initialize
    public async Task Initialize()
    {
        if (IsInitialized)
            return;

        luaEnv = new LuaEnv();
        luaEnv.AddLoader(CustomLoader);

        await LoadLuaPackage();

        IsInitialized = true;

        Debug.Log(
            $"LuaManager Initialize Success. Lua Count:{luaCache.Count}"
        );
        //foreach(var pair in luaCache)
        //{
        //    Debug.Log($"key:{pair.Key}    value:{pair.Value}");
        //}
    }
    private byte[] CustomLoader(ref string filepath)
    {
        string path = filepath.Replace(".", "/");
        if(luaCache.TryGetValue(path,out byte[] bytes))
        {
            return bytes;
        }
        Debug.LogError($"Lua File Not Found:{filepath}");
        return null;
    }
    #endregion
    #region LuaLoad
    private async Task LoadLuaPackage()
    {
        var tcs = new TaskCompletionSource<bool>();

        AddressablesManager.Instance.LoadAssetsWithAddressAsync<TextAsset>(
            new[] { "Lua" },
            map =>
            {
                try
                {
                    luaCache.Clear();
                    foreach (var pair in map)
                    {
                        string path = NormalizeLuaPath(pair.Key);
                        luaCache[path] = pair.Value.bytes;
                    }
                    tcs.SetResult(true);
                }
                catch (Exception e)
                {
                    tcs.SetException(e);
                }
            });
        await tcs.Task;

        await Task.Yield();

        AddressablesManager.Instance.ReleaseAssetsWithAddress<TextAsset>(
            new[] { "Lua" });
    }
    #endregion
    #region Utility
    private string NormalizeLuaPath(string address)
    {
        if(address.StartsWith("Lua/"))
            address= address.Substring(4);
        return address.Replace('\\', '/');
    }
    public bool HasModule(string module)
    {
        return luaCache.ContainsKey(module.Replace(".","/"));
    }
    public T GetGlobal<T>(string name)
    {
        return luaEnv.Global.Get<T>(name);
    }
    public void SetGlobal<T>(string key, T value)
    {
        luaEnv.Global.Set(key, value);
    }
    #endregion
    #region LuaExecute
    public LuaTable Require(string module)
    {
        var ret = luaEnv.DoString($"return require('{module}')", module);
        if (ret == null || ret.Length == 0) return null;
        return ret[0] as LuaTable;
    }
    public object[] DoString(string script,string chunkName = "LuaManager")
    {
        return luaEnv.DoString(script, chunkName);
    }
    #endregion
    #region Dispose
    public void Dispose()
    {
        if (!IsInitialized) return;
        var disposeFunc = GetGlobal<LuaFunction>("CS_OnDispose");
        if(disposeFunc != null)
        {
            disposeFunc.Call();
            disposeFunc.Dispose();
        }
        luaEnv?.Tick();
        luaCache.Clear();
        luaEnv?.Dispose();
        luaEnv = null;
        IsInitialized = false;
        _dispatchUI?.Dispose();
        _dispatchUI = null;
        _dispatchGame?.Dispose();
        _dispatchGame = null;
    }
    #endregion
    #region Tick
    private float lastGCTime = 0f;
    private const float GCInterval = 1f;
    public void Tick()
    {
        if (luaEnv == null)
            return;
        if (Time.realtimeSinceStartup - lastGCTime >= GCInterval)
        {
            luaEnv.Tick();
            lastGCTime = Time.realtimeSinceStartup;
        }
    }
    #endregion
    #region Reload
    public async Task FullReload()
    {
        Dispose();

        await Initialize();
    }
    public async Task Reload()
    {
        luaCache.Clear();
        await LoadLuaPackage();

        luaEnv.DoString(@"
            for k,_ in pairs(package.loaded) do
                package.loaded[k] = nil
            end
        ");
    }
    public void ReloadModule(string module)
    {
        luaEnv.DoString($"package.loaded['{module}'] = nil");
        Require(module);
    }
    #endregion
    #region UIEvent
    private LuaFunction _dispatchUI;
    public void DispatchUIEvent(string evt, object[] args)
    {
        if (!IsInitialized)
        {
            Debug.LogWarning($"[LuaManager] DispatchUIEvent '{evt}' ignored, not initialized.");
            return;
        }
        if(_dispatchUI == null)
            _dispatchUI = luaEnv.Global.GetInPath<LuaFunction>("UIEvent.Dispatch");
        if (args == null || args.Length == 0) _dispatchUI.Call(evt);
        else
        {
            var full = new object[args.Length + 1];
            full[0] = evt;
            System.Array.Copy(args, 0, full, 1, args.Length);
            _dispatchUI.Call(full);
        }
    }
    #endregion
    #region GameEvent
    private LuaFunction _dispatchGame;
    public void DispatchGameEvent(string evt, object[] args)
    {
        if (!IsInitialized)
        {
            Debug.LogWarning($"[LuaManager] DispatchGameEvent '{evt}' ignored, not initialized.");
            return;
        }
        if (_dispatchGame == null)
            _dispatchGame = luaEnv.Global.GetInPath<LuaFunction>("GameEvent.Dispatch");
        if (args == null || args.Length == 0) _dispatchGame.Call(evt);
        else
        {
            var full = new object[args.Length + 1];
            full[0] = evt;
            System.Array.Copy(args, 0, full, 1, args.Length);
            _dispatchGame.Call(full);
        }
    }
    #endregion
}
