using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

public static class LuaAddressGenerator
{
    [MenuItem("Tools/Lua/Refresh Address")]
    public static void Refresh()
    {
        var settings =
            AddressableAssetSettingsDefaultObject.Settings;

        foreach (var group in settings.groups)
        {
            if (group == null)
                continue;

            foreach (var entry in group.entries)
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(
                        entry.guid);

                if (!path.Contains("/Lua/"))
                    continue;

                string address =
                    path.Substring(
                        path.IndexOf("/Lua/") + 5);

                address =
                    address.Replace(".lua.txt", "")
                           .Replace(".lua","")
                           .Replace("\\", "/");

                entry.address =
                    $"Lua/{address}";

                entry.labels.Add("Lua");
            }
        }

        AssetDatabase.SaveAssets();
    }
}