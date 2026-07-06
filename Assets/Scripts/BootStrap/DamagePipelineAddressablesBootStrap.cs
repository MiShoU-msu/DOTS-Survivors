using System.Threading.Tasks;

public class DamagePipelineAddressablesBootStrap : CatalogAddressablesBootStrap
{
    protected override string catalogAddress => "DamagePipelineCatalog";

    protected override void CreateReadySingleton()
    {
        base.CreateReadySingleton<DamagePipelineDatabaseReady>(new DamagePipelineDatabaseReady
        {
            Version = DamagePipelineRuntimeStore.Version
        });
    }

    protected override Task LoadCatalogAsync(string address)
    {
        return DamagePipelineRuntimeStore.LoadAsync(address);
    }

    protected override void ReleaseCatalog()
    {
        DamagePipelineRuntimeStore.Release();
    }
}
