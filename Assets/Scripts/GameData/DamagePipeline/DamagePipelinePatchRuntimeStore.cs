using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class DamagePipelinePatchRuntimeStore
{
    private static readonly Dictionary<int, DamagePipelinePatchConfig> ConfigById = new Dictionary<int, DamagePipelinePatchConfig>();

    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }

    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ConfigById.Clear();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<DamagePipelinePatchCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"PipelinePatchCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        if (catalog.patches != null)
        {
            foreach (var config in catalog.patches)
            {
                if (config == null)
                {
                    continue;
                }

                if (ConfigById.ContainsKey(config.patchId))
                {
                    Debug.LogError($"Same PipelinePatch patchId at runtime: {config.patchId}", config);
                    continue;
                }

                ConfigById.Add(config.patchId, config);
            }
        }

        Version++;
        IsReady = true;

        Debug.Log($"PipelinePatchRuntimeStore loaded. Count: {ConfigById.Count}, Version: {Version}");
    }

    private static Task<DamagePipelinePatchCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<DamagePipelinePatchCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<DamagePipelinePatchCatalogConfig>(
            address,
            (AsyncOperationHandle<DamagePipelinePatchCatalogConfig> handle) =>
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

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<DamagePipelinePatchCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"PipelinePatchCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    public static bool TryGetById(int patchId, out DamagePipelinePatchConfig config)
    {
        return ConfigById.TryGetValue(patchId, out config);
    }

    public static bool TryBuildPatch(int patchId, out PipelinePatch patch)
    {
        if (TryGetById(patchId, out var config))
        {
            patch = config.ToRuntimePatch();
            return true;
        }

        patch = default;
        return false;
    }

    public static void Release()
    {
        ConfigById.Clear();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<DamagePipelinePatchCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }
}
