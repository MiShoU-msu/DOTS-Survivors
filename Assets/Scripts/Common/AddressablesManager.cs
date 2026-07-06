using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Schema;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

public class AddressablesHandleBase
{
    public uint referenceCount;
    public virtual void ReleaseHandle() { }
}
public class AddressablesHandle<T> : AddressablesHandleBase
{
    public AsyncOperationHandle<T> handle;
    public override void ReleaseHandle()
    {
        if (handle.IsValid())
            Addressables.Release(handle);
    }
}
public class AddressablesListHandle<T> : AddressablesHandleBase
{
    public AsyncOperationHandle<IList<T>> handle;
    public override void ReleaseHandle()
    {
        if (handle.IsValid())
            Addressables.Release(handle);
    }
}
public class AddressablesDictionaryHandle<T> : AddressablesHandleBase
{
    public Dictionary<string, T> result = new Dictionary<string, T>();

    public bool isDone;

    public List<AsyncOperationHandle> handles = new List<AsyncOperationHandle>();

    public List<UnityAction<Dictionary<string, T>>> callbacks = new List<UnityAction<Dictionary<string, T>>>();

    public override void ReleaseHandle()
    {
        var tempHandles = handles.ToArray();
        handles.Clear();

        foreach (var handle in tempHandles)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        result.Clear();
        callbacks.Clear();
    }
}

public class AddressablesManager : Singleton<AddressablesManager>
{
    private AddressablesManager() { }
    private Dictionary<string, AddressablesHandleBase> dic = new Dictionary<string, AddressablesHandleBase>();
    //private Dictionary<string,>
    public void LoadAsync<T>(string name, UnityAction<AsyncOperationHandle<T>> callback)
    {
        string key = typeof(T).FullName + "_" + name;
        if (dic.ContainsKey(key))
        {
            var cacheHandle = (dic[key] as AddressablesHandle<T>).handle;
            if (cacheHandle.IsDone)
            {
                if (cacheHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    callback(cacheHandle);
                }
            }
            else
            {
                cacheHandle.Completed += (obj) =>
                {
                    if (obj.Status == AsyncOperationStatus.Succeeded)
                    {
                        callback(obj);
                    }
                };
            }
            dic[key].referenceCount++;
            return;
        }
        var handle = Addressables.LoadAssetAsync<T>(name);
        dic.Add(key, new AddressablesHandle<T>
        {
            handle = handle,
            referenceCount = 1
        });
        handle.Completed += (obj) =>
        {
            if (obj.Status == AsyncOperationStatus.Succeeded)
            {
                callback(obj);
            }
            else
            {
                Debug.LogWarning($"{key},资源加载失败");
                if (dic.ContainsKey(key))
                {
                    dic[key].ReleaseHandle();
                    dic.Remove(key);
                }
            }
        };
    }
    private string GetKeysHash(IEnumerable<string> keys)
    {
        var sorted = keys.OrderBy(k => k);
        return string.Join("|", sorted);
    }
    public void LoadAsync<T>(IEnumerable<string> names, UnityAction<AsyncOperationHandle<IList<T>>> callback, Addressables.MergeMode mode = Addressables.MergeMode.Intersection)
    {
        string key = $"{typeof(T).FullName}_{(int)mode}_{GetKeysHash(names)}";
        if (dic.ContainsKey(key))
        {
            var cacheHandle = (dic[key] as AddressablesListHandle<T>).handle;
            if (cacheHandle.IsDone)
            {
                if (cacheHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    callback(cacheHandle);
                }
            }
            else
            {
                cacheHandle.Completed += (obj) =>
                {
                    if (obj.Status == AsyncOperationStatus.Succeeded)
                    {
                        callback(obj);
                    }
                };
            }
            dic[key].referenceCount++;
            return;
        }
        var handle = Addressables.LoadAssetsAsync<T>(names, null, mode);
        dic.Add(key, new AddressablesListHandle<T>
        {
            handle = handle,
            referenceCount = 1
        });
        handle.Completed += (obj) =>
        {
            if (obj.Status == AsyncOperationStatus.Succeeded)
            {
                callback(obj);
            }
            else
            {
                Debug.LogWarning($"{key}, 批量资源加载失败");
                if (dic.ContainsKey(key))
                {
                    dic[key].ReleaseHandle();
                    dic.Remove(key);
                }
            }
        };
    }
    public void Release<T>(string name)
    {
        string key = typeof(T).FullName + "_" + name;
        if (dic.ContainsKey(key))
        {
            dic[key].referenceCount--;
            if (dic[key].referenceCount == 0)
            {
                dic[key].ReleaseHandle();
                dic.Remove(key);
            }
        }
    }
    public void Release<T>(IEnumerable<string> names, Addressables.MergeMode mode = Addressables.MergeMode.Intersection)
    {
        string key = $"{typeof(T).FullName}_{(int)mode}_{GetKeysHash(names)}";
        if (dic.ContainsKey(key))
        {
            dic[key].referenceCount--;
            if (dic[key].referenceCount == 0)
            {
                dic[key].ReleaseHandle();
                dic.Remove(key);
            }
        }
    }
    public void Clear()
    {
        foreach (var item in dic.Values)
        {
            item.ReleaseHandle();
        }
        dic.Clear();
    }
    public void LoadAssetsWithAddressAsync<T>(IEnumerable<string> names, UnityAction<Dictionary<string, T>> callback, Addressables.MergeMode mode = Addressables.MergeMode.Union)
    {
        string key = $"AddressMap_{typeof(T).FullName}_{(int)mode}_{GetKeysHash(names)}";

        if (dic.TryGetValue(key, out var cache))
        {
            var mapHandle = cache as AddressablesDictionaryHandle<T>;
            cache.referenceCount++;

            if (mapHandle.isDone)
            {
                callback.Invoke(new Dictionary<string, T>(mapHandle.result));
            }
            else
            {
                if (callback != null)
                    mapHandle.callbacks.Add(callback);
            }
            return;
        }

        var handleWrapper = new AddressablesDictionaryHandle<T>
        {
            referenceCount = 1
        };
        if (callback != null)
            handleWrapper.callbacks.Add(callback);

        dic.Add(key, handleWrapper);

        var locationHandle = Addressables.LoadResourceLocationsAsync(names, mode);

        locationHandle.Completed += locationOp =>
        {
            if (locationOp.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"Location加载失败：{key}");

                var callbacks = handleWrapper.callbacks.ToArray();
                foreach (var cb in callbacks)
                    cb?.Invoke(null);

                handleWrapper.ReleaseHandle();
                dic.Remove(key);
                return;
            }

            var locations = locationOp.Result.ToList();
            Addressables.Release(locationOp);

            if (locations.Count == 0)
            {
                handleWrapper.isDone = true;

                var callbacks = handleWrapper.callbacks.ToArray();
                handleWrapper.callbacks.Clear();

                var result = new Dictionary<string, T>(handleWrapper.result);

                foreach (var cb in callbacks)
                    cb?.Invoke(result);
                return;
            }
            int remainCount = locations.Count;

            foreach (var location in locations)
            {
                var assetHandle = Addressables.LoadAssetAsync<T>(location);

                handleWrapper.handles.Add(assetHandle);
                assetHandle.Completed += assetOp =>
                {
                    if (assetOp.Status == AsyncOperationStatus.Succeeded)
                    {
                        string address = location.PrimaryKey;
                        handleWrapper.result[address] = assetOp.Result;
                    }
                    else
                    {
                        Debug.LogWarning($"资源加载失败:{location.PrimaryKey}");
                    }
                    remainCount--;
                    if (remainCount == 0)
                    {
                        handleWrapper.isDone = true;

                        var callbacks = handleWrapper.callbacks.ToArray();
                        handleWrapper.callbacks.Clear();

                        var result = new Dictionary<string, T>(handleWrapper.result);
                        
                        foreach (var cb in callbacks)
                        {
                            cb?.Invoke(result);
                        }
                    }
                };
            }
        };
    }
    public void ReleaseAssetsWithAddress<T>(IEnumerable<string> names, Addressables.MergeMode mode = Addressables.MergeMode.Union)
    {
        string key = $"AddressMap_{typeof(T).FullName}_{(int)mode}_{GetKeysHash(names)}";

        if (!dic.TryGetValue(key, out var handle))
            return;

        handle.referenceCount--;

        if (handle.referenceCount <= 0)
        {
            handle.ReleaseHandle();

            dic.Remove(key);
        }
    }
}
