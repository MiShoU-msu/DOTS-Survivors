using Unity.Entities;
using UnityEngine;

public abstract class CatalogAddressablesBootStrap : MonoBehaviour
{
    [SerializeField]
    protected abstract string catalogAddress { get; }

    protected virtual async void Awake()
    {

        await LoadCatalogAsync(catalogAddress);
        CreateReadySingleton();
    }

    protected virtual void OnDestroy()
    {
        ReleaseCatalog();
    }

    protected abstract System.Threading.Tasks.Task LoadCatalogAsync(string address);

    protected abstract void ReleaseCatalog();

    protected abstract void CreateReadySingleton();

    protected void CreateReadySingleton<TReady>(TReady readyComponent)
        where TReady : unmanaged, IComponentData
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null)
        {
            Debug.LogError($"DefaultGameObjectInjectionWorld is null. {typeof(TReady).Name} was not created.");
            return;
        }

        var em = world.EntityManager;
        var query = em.CreateEntityQuery(typeof(TReady));

        if (query.IsEmpty)
        {
            var entity = em.CreateEntity(typeof(TReady));
            em.SetComponentData(entity, readyComponent);
        }
        else
        {
            var entity = query.GetSingletonEntity();
            em.SetComponentData(entity, readyComponent);
        }

        query.Dispose();
    }
}
