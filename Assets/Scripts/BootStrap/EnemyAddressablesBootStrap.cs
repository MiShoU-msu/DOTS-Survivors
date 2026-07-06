using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class EnemyAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "EnemyConfigCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<EnemyDatabaseReady>(new EnemyDatabaseReady
        {
            Version = EnemyRuntimeStore.Version,
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return EnemyRuntimeStore.LoadAsync(address);
    }

    protected override void ReleaseCatalog()
    {
        EnemyRuntimeStore.Release();
    }
}
