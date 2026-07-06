using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Scripting;

public class LuaAddressablesManager : Singleton<LuaAddressablesManager>
{

    private LuaAddressablesManager() { }

    #region GameObject

    public void LoadGameObject(string name, Action<GameObject> callback)
    {
        AddressablesManager.Instance.LoadAsync<GameObject>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseGameObject(string name)
    {
        AddressablesManager.Instance.Release<GameObject>(name);
    }

    public void LoadGameObjects(string[] names, Action<IList<GameObject>> callback)
    {
        AddressablesManager.Instance.LoadAsync<GameObject>(
            names,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseGameObjects(string[] names)
    {
        AddressablesManager.Instance.Release<GameObject>(names);
    }

    #endregion

    #region Sprite

    public void LoadSprite(string name, Action<Sprite> callback)
    {
        AddressablesManager.Instance.LoadAsync<Sprite>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseSprite(string name)
    {
        AddressablesManager.Instance.Release<Sprite>(name);
    }

    public void LoadSprites(string[] names, Action<IList<Sprite>> callback)
    {
        AddressablesManager.Instance.LoadAsync<Sprite>(
            names,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseSprites(string[] names)
    {
        AddressablesManager.Instance.Release<Sprite>(names);
    }

    #endregion

    #region AudioClip

    public void LoadAudioClip(string name, Action<AudioClip> callback)
    {
        AddressablesManager.Instance.LoadAsync<AudioClip>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseAudioClip(string name)
    {
        AddressablesManager.Instance.Release<AudioClip>(name);
    }

    #endregion

    #region Material

    public void LoadMaterial(string name, Action<Material> callback)
    {
        AddressablesManager.Instance.LoadAsync<Material>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseMaterial(string name)
    {
        AddressablesManager.Instance.Release<Material>(name);
    }

    #endregion

    #region Texture2D

    public void LoadTexture(string name, Action<Texture2D> callback)
    {
        AddressablesManager.Instance.LoadAsync<Texture2D>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseTexture(string name)
    {
        AddressablesManager.Instance.Release<Texture2D>(name);
    }

    #endregion

    #region TextAsset

    public void LoadTextAsset(string name, Action<TextAsset> callback)
    {
        AddressablesManager.Instance.LoadAsync<TextAsset>(
            name,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    public void ReleaseTextAsset(string name)
    {
        AddressablesManager.Instance.Release<TextAsset>(name);
    }

    #endregion

    #region General Load Asset
    private static readonly Dictionary<string, Type> TypeMap =
        new Dictionary<string, Type>()
        {
            { "GameObject", typeof(GameObject) },
            { "Sprite", typeof(Sprite) },
            { "AudioClip", typeof(AudioClip) },
            { "Material", typeof(Material) },
            { "Texture2D", typeof(Texture2D) },
            { "TextAsset", typeof(TextAsset) },
            { "Object", typeof(UnityEngine.Object) },
        };

    private static readonly Dictionary<Type, MethodInfo> LoadMethodCache =
        new Dictionary<Type, MethodInfo>();

    private static readonly Dictionary<Type, MethodInfo> ReleaseMethodCache =
        new Dictionary<Type, MethodInfo>();

    public void LoadAsset(string typeName, string assetName, Action<UnityEngine.Object> callback)
    {
        Type type = GetTypeByName(typeName);

        if (type == null)
        {
            Debug.LogError($"[LuaAddressablesManager] Unknown Type : {typeName}");
            return;
        }

        if (!LoadMethodCache.TryGetValue(type, out var method))
        {
            method = typeof(LuaAddressablesManager)
                .GetMethod(
                    nameof(LoadAssetInternal),
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .MakeGenericMethod(type);

            LoadMethodCache[type] = method;
        }

        method.Invoke(
            this,
            new object[]
            {
                assetName,
                callback
            });
    }

    public void ReleaseAsset(string typeName, string assetName)
    {
        Type type = GetTypeByName(typeName);

        if (type == null)
        {
            Debug.LogError($"[LuaAddressablesManager] Unknown Type : {typeName}");
            return;
        }

        if (!ReleaseMethodCache.TryGetValue(type, out var method))
        {
            method = typeof(LuaAddressablesManager)
                .GetMethod(
                    nameof(ReleaseAssetInternal),
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .MakeGenericMethod(type);

            ReleaseMethodCache[type] = method;
        }

        method.Invoke(
            this,
            new object[]
            {
                assetName
            });
    }

    private void LoadAssetInternal<T>(string assetName, Action<UnityEngine.Object> callback) where T : UnityEngine.Object
    {
        AddressablesManager.Instance.LoadAsync<T>(
            assetName,
            handle =>
            {
                callback?.Invoke(handle.Result);
            });
    }

    private void ReleaseAssetInternal<T>(string assetName) where T : UnityEngine.Object
    {
        AddressablesManager.Instance.Release<T>(assetName);
    }

    private static Type GetTypeByName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
            return null;

        if (TypeMap.TryGetValue(typeName, out var type))
            return type;

        return null;
    }
    #endregion

    #region General Load Assets
    private static readonly Dictionary<Type, MethodInfo> LoadListMethodCache = new Dictionary<Type, MethodInfo>();

    private static readonly Dictionary<Type, MethodInfo> ReleaseListMethodCache = new Dictionary<Type, MethodInfo>();

    public void LoadAssets(string typeName, string[] keys, Action<IList<UnityEngine.Object>> callback, Addressables.MergeMode mergeMode = Addressables.MergeMode.Intersection)
    {
        Type type = GetTypeByName(typeName);

        if (type == null)
        {
            Debug.LogError(
                $"[LuaAddressablesManager] Unknown Type : {typeName}");
            return;
        }

        if (!LoadListMethodCache.TryGetValue(type, out var method))
        {
            method = typeof(LuaAddressablesManager)
                .GetMethod(
                    nameof(LoadAssetsInternal),
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .MakeGenericMethod(type);

            LoadListMethodCache[type] = method;
        }

        method.Invoke(
            this,
            new object[]
            {
            keys,
            mergeMode,
            callback
            });
    }

    public void ReleaseAssets(string typeName, string[] keys, Addressables.MergeMode mergeMode = Addressables.MergeMode.Intersection)
    {
        Type type = GetTypeByName(typeName);

        if (type == null)
        {
            Debug.LogError(
                $"[LuaAddressablesManager] Unknown Type : {typeName}");
            return;
        }

        if (!ReleaseListMethodCache.TryGetValue(type, out var method))
        {
            method = typeof(LuaAddressablesManager)
                .GetMethod(
                    nameof(ReleaseAssetsInternal),
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .MakeGenericMethod(type);

            ReleaseListMethodCache[type] = method;
        }

        method.Invoke(
            this,
            new object[]
            {
            keys,
            mergeMode
            });
    }

    private void LoadAssetsInternal<T>(string[] keys, Addressables.MergeMode mergeMode, Action<IList<UnityEngine.Object>> callback)
    where T : UnityEngine.Object
    {
        AddressablesManager.Instance.LoadAsync<T>(
            keys,
            handle =>
            {
                if (handle.Status != AsyncOperationStatus.Succeeded)
                {
                    callback?.Invoke(null);
                    return;
                }

                List<UnityEngine.Object> result =
                    new List<UnityEngine.Object>();

                foreach (var item in handle.Result)
                {
                    result.Add(item);
                }

                callback?.Invoke(result);
            },
            mergeMode);
    }

    private void ReleaseAssetsInternal<T>(string[] keys, Addressables.MergeMode mergeMode)
        where T : UnityEngine.Object
    {
        AddressablesManager.Instance.Release<T>(
            keys,
            mergeMode);
    }
    #endregion

    #region AOT Preserve
    [Preserve]
    private static void __AotPreserve()
    {
        var inst = Instance;

        inst.LoadAssetInternal<GameObject>(null, null);
        inst.LoadAssetInternal<Sprite>(null, null);
        inst.LoadAssetInternal<AudioClip>(null, null);
        inst.LoadAssetInternal<Material>(null, null);
        inst.LoadAssetInternal<Texture2D>(null, null);
        inst.LoadAssetInternal<TextAsset>(null, null);
        inst.LoadAssetInternal<UnityEngine.Object>(null, null);

        inst.ReleaseAssetInternal<GameObject>(null);
        inst.ReleaseAssetInternal<Sprite>(null);
        inst.ReleaseAssetInternal<AudioClip>(null);
        inst.ReleaseAssetInternal<Material>(null);
        inst.ReleaseAssetInternal<Texture2D>(null);
        inst.ReleaseAssetInternal<TextAsset>(null);
        inst.ReleaseAssetInternal<UnityEngine.Object>(null);

        inst.LoadAssetsInternal<GameObject>(null, default, null);
        inst.LoadAssetsInternal<Sprite>(null, default, null);
        inst.LoadAssetsInternal<AudioClip>(null, default, null);
        inst.LoadAssetsInternal<Material>(null, default, null);
        inst.LoadAssetsInternal<Texture2D>(null, default, null);
        inst.LoadAssetsInternal<TextAsset>(null, default, null);
        inst.LoadAssetsInternal<UnityEngine.Object>(null, default, null);

        inst.ReleaseAssetsInternal<GameObject>(null, default);
        inst.ReleaseAssetsInternal<Sprite>(null, default);
        inst.ReleaseAssetsInternal<AudioClip>(null, default);
        inst.ReleaseAssetsInternal<Material>(null, default);
        inst.ReleaseAssetsInternal<Texture2D>(null, default);
        inst.ReleaseAssetsInternal<TextAsset>(null, default);
        inst.ReleaseAssetsInternal<UnityEngine.Object>(null, default);
    }
    #endregion
}