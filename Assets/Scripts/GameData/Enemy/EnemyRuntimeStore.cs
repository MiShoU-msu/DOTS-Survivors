using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public class EnemyRuntimeStore : MonoBehaviour
{
    private static readonly Dictionary<int, EnemyConfig> ConfigById = new Dictionary<int, EnemyConfig>();

    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }

    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ConfigById.Clear();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<EnemyCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"EnemyCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        if (catalog.enemies != null)
        {
            foreach (var enemy in catalog.enemies)
            {
                if (enemy == null)
                {
                    continue;
                }

                if (ConfigById.ContainsKey(enemy.id))
                {
                    Debug.LogError($"Same Enemy id at runtime: {enemy.id}", enemy);
                    continue;
                }

                ConfigById.Add(enemy.id, enemy);
            }
        }

        Version++;
        IsReady = true;

        Debug.Log($"EnemyRuntimeStore loaded. Count: {ConfigById.Count}, Version: {Version}");
    }

    private static Task<EnemyCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<EnemyCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<EnemyCatalogConfig>(
            address,
            (AsyncOperationHandle<EnemyCatalogConfig> handle) =>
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

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<EnemyCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"EnemyCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    public static bool TryGetById(int id, out EnemyConfig config)
    {
        return ConfigById.TryGetValue(id, out config);
    }

    public static void Release()
    {
        ConfigById.Clear();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<EnemyCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }
}
