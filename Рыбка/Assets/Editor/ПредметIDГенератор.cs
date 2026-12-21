using UnityEditor;
using UnityEngine;

public class ПредметIDГенератор : AssetPostprocessor
{
    static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
        {
            Предмет item = AssetDatabase.LoadAssetAtPath<Предмет>(path);

            if (item != null && string.IsNullOrEmpty(item.id))
            {
                item.id = GetNextId();
                EditorUtility.SetDirty(item);
                AssetDatabase.SaveAssets();
            }
        }
    }

    private static string GetNextId()
    {
        string[] guids = AssetDatabase.FindAssets("t:Предмет");

        int max = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Предмет asset = AssetDatabase.LoadAssetAtPath<Предмет>(path);

            if (asset == null || string.IsNullOrWhiteSpace(asset.id))
                continue;

            if (int.TryParse(asset.id, out int num) && num > max)
                max = num;
        }

        return (max + 1).ToString("D5");
    }
}