using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Entities;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class DamagePipelineRuntimeStore
{
    private static readonly Dictionary<int, DamagePipelineConfig> ConfigById = new Dictionary<int, DamagePipelineConfig>();
    private static readonly Dictionary<int, BlobAssetReference<DamagePipelineBlob>> BlobById = new Dictionary<int, BlobAssetReference<DamagePipelineBlob>>();

    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }

    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ClearRuntimeData();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<DamagePipelineCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"DamagePipelineCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        if (catalog.pipelines != null)
        {
            foreach (var config in catalog.pipelines)
            {
                if (config == null)
                {
                    continue;
                }

                if (ConfigById.ContainsKey(config.pipelineId))
                {
                    Debug.LogError($"Same DamagePipeline PipelineId at runtime: {config.pipelineId}", config);
                    continue;
                }

                ConfigById.Add(config.pipelineId, config);
                BlobById.Add(config.pipelineId, config.BuildBlob());
            }
        }

        Version++;
        IsReady = true;

        Debug.Log($"DamagePipelineRuntimeStore loaded. Count: {BlobById.Count}, Version: {Version}");
    }

    private static Task<DamagePipelineCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<DamagePipelineCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<DamagePipelineCatalogConfig>(
            address,
            (AsyncOperationHandle<DamagePipelineCatalogConfig> handle) =>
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

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<DamagePipelineCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"DamagePipelineCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    public static bool TryGetConfig(int pipelineId, out DamagePipelineConfig config)
    {
        return ConfigById.TryGetValue(pipelineId, out config);
    }

    public static bool TryGetBlob(int pipelineId, out BlobAssetReference<DamagePipelineBlob> blob)
    {
        return BlobById.TryGetValue(pipelineId, out blob);
    }

    public static void Release()
    {
        ClearRuntimeData();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<DamagePipelineCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }

    private static void ClearRuntimeData()
    {
        foreach (var kv in BlobById)
        {
            if (kv.Value.IsCreated)
            {
                kv.Value.Dispose();
            }
        }

        BlobById.Clear();
        ConfigById.Clear();
    }
}