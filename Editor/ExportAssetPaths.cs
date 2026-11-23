using System.IO;
using UnityEditor;

namespace DrSakuu.Humr.Editor
{
    public enum ReplaceExistingAction
    {
        Ask = 0,
        Replace = 1,
        Rename = 2
    }

    internal static class ExportAssetPaths
    {
        internal const string HumrPath = "Assets/HUMR";
        internal static ReplaceExistingAction ReplaceExisting
        {
            get => (ReplaceExistingAction)EditorPrefs.GetInt("DrSakuu.Humr.ReplaceExisting", 0);
            set => EditorPrefs.SetInt("DrSakuu.Humr.ReplaceExisting", (int)value);
        }

        internal static string GetAssetPath(string subFolder, string targetName, string fileName, string extension)
        {
            var folderPath = Path.Combine(HumrPath, subFolder, PathUtils.SanitizeFileName(targetName));
            PathUtils.CreateDirectoryIfNotExist(folderPath);

            return Path.Combine(folderPath, $"{PathUtils.SanitizeFileName(fileName)}.{extension}").Replace('\\', '/');
        }

        internal static string ResolveExistingAssetPath(string assetPath, ReplaceExistingAction replaceExisting)
        {
            if (!File.Exists(assetPath))
                return assetPath;

            if (replaceExisting == ReplaceExistingAction.Ask)
            {
                var replace = EditorUtility.DisplayDialog(
                    "Asset Already Exists",
                    $"An asset already exists at:\n\n{assetPath}\n\nWhat would you like to do?",
                    "Replace",
                    "Rename");

                replaceExisting = replace
                    ? ReplaceExistingAction.Replace
                    : ReplaceExistingAction.Rename;
            }

            switch (replaceExisting)
            {
                case ReplaceExistingAction.Replace:
                    AssetDatabase.DeleteAsset(assetPath);
                    return assetPath;

                case ReplaceExistingAction.Rename:
                    return AssetDatabase.GenerateUniqueAssetPath(assetPath);

                default:
                    return assetPath;
            }
        }
    }
}
