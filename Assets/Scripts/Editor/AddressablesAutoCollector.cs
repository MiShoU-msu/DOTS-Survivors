using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

public static class AddressablesAutoCollector
{
    private static AddressableAssetSettings Settings => AddressableAssetSettingsDefaultObject.Settings;

    /// <summary>
    /// 将指定路径下所有未加入Addressables的资源加入默认Group
    /// </summary>
    [MenuItem("Tools/Addressables/Collect To Default Group")]
    public static void Collect()
    {
        string path = Application.dataPath + "/Scripts/Lua";

        if (Settings == null)
        {
            Debug.LogError("Addressables Settings 未找到");
            return;
        }

        string projectPath = Application.dataPath.Replace("Assets", "");

        string relativePath = path.Replace(projectPath, "");
        relativePath = relativePath.Replace("\\", "/");

        Debug.Log($"扫描路径: {relativePath}");

        var allFiles = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);

        int addedCount = 0;

        foreach (var file in allFiles)
        {
            if (file.EndsWith(".meta")) continue;

            string assetPath = file.Replace(projectPath, "").Replace("\\", "/");

            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
                continue;

            var entry = Settings.FindAssetEntry(guid);

            if (entry != null)
                continue;

            AddressableAssetGroup defaultGroup = Settings.DefaultGroup;

            var newEntry = Settings.CreateOrMoveEntry(guid, defaultGroup);

            newEntry.address = assetPath;

            addedCount++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Addressables 自动收集完成，新增 {addedCount} 个资源");
    }
}