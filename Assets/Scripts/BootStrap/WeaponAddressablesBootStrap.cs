using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class WeaponAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "WeaponConfigCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<WeaponDatabaseReady>(new WeaponDatabaseReady
        {
            Version = WeaponRuntimeStore.Version
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return WeaponRuntimeStore.LoadAsync(address);
    }

    protected override void ReleaseCatalog()
    {
        WeaponRuntimeStore.Release();
    }
}
