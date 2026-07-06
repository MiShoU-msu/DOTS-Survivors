using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

public static class WeaponRuntimeStore
{
    private static readonly Dictionary<int, WeaponConfig> ConfigById = new Dictionary<int, WeaponConfig>();

    private static string loadedAddress;

    public static bool IsReady { get; private set; }
    public static int Version { get; private set; }
    public static async Task LoadAsync(string address)
    {
        IsReady = false;
        ConfigById.Clear();

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<WeaponCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }

        var catalog = await LoadCatalogAsync(address);

        if (catalog == null)
        {
            Debug.LogError($"WeaponCatalog load failed. Address: {address}");
            return;
        }

        loadedAddress = address;

        if (catalog.weapons != null)
        {
            foreach (var weapon in catalog.weapons)
            {
                if (weapon == null)
                {
                    continue;
                }

                if (ConfigById.ContainsKey(weapon.id))
                {
                    Debug.LogError($"Same Weapon id at runtime: {weapon.id}", weapon);
                    continue;
                }

                ConfigById.Add(weapon.id, weapon);
            }
        }

        Version++;
        IsReady = true;

        Debug.Log($"WeaponRuntimeStore loaded. Count: {ConfigById.Count}, Version: {Version}");
    }
    private static Task<WeaponCatalogConfig> LoadCatalogAsync(string address)
    {
        var source = new TaskCompletionSource<WeaponCatalogConfig>();

        AddressablesManager.Instance.LoadAsync<WeaponCatalogConfig>(
            address,
            (AsyncOperationHandle<WeaponCatalogConfig> handle) =>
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

    private static async Task CompleteWithTimeoutAsync(TaskCompletionSource<WeaponCatalogConfig> source, string address)
    {
        await Task.Delay(10000);

        if (source.Task.IsCompleted)
        {
            return;
        }

        Debug.LogError($"WeaponCatalog load timeout. Address: {address}");
        source.TrySetResult(null);
    }

    public static bool TryGetById(int id, out WeaponConfig config)
    {
        return ConfigById.TryGetValue(id, out config);
    }

    public static void Release()
    {
        ConfigById.Clear();
        IsReady = false;

        if (!string.IsNullOrEmpty(loadedAddress))
        {
            AddressablesManager.Instance.Release<WeaponCatalogConfig>(loadedAddress);
            loadedAddress = null;
        }
    }
}
