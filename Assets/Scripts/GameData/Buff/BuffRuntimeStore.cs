using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class BuffRuntimeStore
{
    private static readonly Dictionary<int, BuffConfig> ConfigById = new Dictionary<int, BuffConfig>();

    private static BlobAssetReference<BuffDatabaseBlob> database;
    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }

    public static BlobAssetReference<BuffDatabaseBlob> Database => database;

    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ClearRuntimeData();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<BuffCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"BuffCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        if (catalog.buffs != null)
        {
            foreach (var config in catalog.buffs)
            {
                if (config == null)
                {
                    continue;
                }

                if (ConfigById.ContainsKey(config.buffId))
                {
                    Debug.LogError($"Same Buff buffId at runtime: {config.buffId}", config);
                    continue;
                }

                ConfigById.Add(config.buffId, config);
            }
        }

        database = BuildDatabase(catalog);

        Version++;
        IsReady = true;

        Debug.Log($"BuffRuntimeStore loaded. Count: {ConfigById.Count}, Version: {Version}");
    }

    private static Task<BuffCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<BuffCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<BuffCatalogConfig>(
            address,
            (AsyncOperationHandle<BuffCatalogConfig> handle) =>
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

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<BuffCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"BuffCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    private static BlobAssetReference<BuffDatabaseBlob> BuildDatabase(BuffCatalogConfig catalog)
    {
        using var builder = new BlobBuilder(Allocator.Temp);

        ref var root = ref builder.ConstructRoot<BuffDatabaseBlob>();

        int count = catalog.buffs == null ? 0 : catalog.buffs.Length;
        var buffs = builder.Allocate(ref root.Buffs, count);

        for (int i = 0; i < count; i++)
        {
            var config = catalog.buffs[i];
            if (config == null)
            {
                buffs[i] = default;
                continue;
            }

            buffs[i] = config.ToBlob();
        }

        return builder.CreateBlobAssetReference<BuffDatabaseBlob>(Allocator.Persistent);
    }

    public static bool TryGetConfig(int buffId, out BuffConfig config)
    {
        return ConfigById.TryGetValue(buffId, out config);
    }

    public static void Release()
    {
        ClearRuntimeData();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<BuffCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }

    private static void ClearRuntimeData()
    {
        ConfigById.Clear();

        if (database.IsCreated)
        {
            database.Dispose();
            database = default;
        }
    }
}