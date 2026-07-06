using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class AttributeSetRuntimeStore
{
    private static readonly Dictionary<int, AttributeSetConfig> ById = new Dictionary<int, AttributeSetConfig>();
    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }

    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ById.Clear();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<AttributeSetCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"AttributeSetCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        foreach (var item in catalog.AttributeSets)
        {
            if (item == null)
            {
                continue;
            }

            if (ById.ContainsKey(item.id))
            {
                Debug.LogError($"Duplicate AttributeSet id at runtime: {item.id}", item);
                continue;
            }

            ById.Add(item.id, item);
        }

        Version++;
        IsReady = true;

        Debug.Log($"AttributeSetRuntimeStore loaded. Count: {ById.Count}, Version: {Version}");
    }

    private static Task<AttributeSetCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<AttributeSetCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<AttributeSetCatalogConfig>(
            address,
            (AsyncOperationHandle<AttributeSetCatalogConfig> handle) =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    source.TrySetResult(handle.Result);
                }
                else
                {
                    source.TrySetResult(null);
                }
            });

        _ = CompleteWithTimeoutAsync(source, address);

        return source.Task;
    }

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<AttributeSetCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"AttributeSetCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    public static bool TryGetById(int id, out AttributeSetConfig config)
    {
        return ById.TryGetValue(id, out config);
    }

    public static void Release()
    {
        ById.Clear();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<AttributeSetCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }
}
