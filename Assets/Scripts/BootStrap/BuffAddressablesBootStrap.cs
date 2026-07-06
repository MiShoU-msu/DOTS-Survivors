using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class BuffAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "BuffCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<BuffDatabaseReady>(new BuffDatabaseReady
        {
            Version = BuffRuntimeStore.Version
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return BuffRuntimeStore.LoadAsync(address);
    }

    protected override void ReleaseCatalog()
    {
        BuffRuntimeStore.Release();
    }
}
