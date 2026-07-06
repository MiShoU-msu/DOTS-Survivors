using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BootStrap : MonoBehaviour
{
    // Start is called before the first frame update
    async void Start()
    {
        InitTagTypeRegistry();
        #region Init CatalogAddressables
        var catalogObject = new GameObject("CatalogAddressablesBootStrap");
        catalogObject.AddComponent<AttributeSetAddressablesBootStrap>();
        catalogObject.AddComponent<DamagePipelineAddressablesBootStrap>();
        catalogObject.AddComponent<DamagePipelinePatchAddressablesBootStrap>();
        catalogObject.AddComponent<BuffAddressablesBootStrap>();
        catalogObject.AddComponent<WeaponAddressablesBootStrap>();
        catalogObject.AddComponent<EnemyAddressablesBootStrap>();
        DontDestroyOnLoad(catalogObject);
        #endregion
        #region Init LuaManager
        await LuaManager.Instance.Initialize();

        LuaManager.Instance.DoString("require('App/GameApp').Init()");

        var go = new GameObject("GameLauncher");
        go.AddComponent<GameLauncher>();
        DontDestroyOnLoad(go);
        #endregion
        SceneManager.LoadScene("TitleScene");
    }

    private void InitTagTypeRegistry()
    {
        TagTypeRegistry.Register<PlayerTag>("PlayerTag");
        TagTypeRegistry.Register<GemCollectCount>("GemCollectCount");
        TagTypeRegistry.Register<EnemyTag>("EnemyTag");
        TagTypeRegistry.Register<EnemySpawnerData>("EnemySpawnerData");
    }
}
