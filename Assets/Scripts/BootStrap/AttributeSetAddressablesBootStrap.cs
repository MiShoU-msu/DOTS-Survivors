using System.Threading.Tasks;

public class AttributeSetAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "AttributeSetCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<AttributeSetDatabaseReady>(new AttributeSetDatabaseReady
        {
            Version = AttributeSetRuntimeStore.Version
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return AttributeSetRuntimeStore.LoadAsync(catalogAddress);
    }

    protected override void ReleaseCatalog()
    {
        AttributeSetRuntimeStore.Release();
    }
}
