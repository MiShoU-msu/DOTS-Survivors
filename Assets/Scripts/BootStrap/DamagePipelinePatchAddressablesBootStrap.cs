using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class DamagePipelinePatchAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "DamagePipelinePatchCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<DamagePipelinePatchDatabaseReady>(new DamagePipelinePatchDatabaseReady
        {
            Version = DamagePipelinePatchRuntimeStore.Version
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return DamagePipelinePatchRuntimeStore.LoadAsync(address);
    }

    protected override void ReleaseCatalog()
    {
        DamagePipelinePatchRuntimeStore.Release();
    }
}
