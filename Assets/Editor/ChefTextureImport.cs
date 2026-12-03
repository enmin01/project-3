using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ChefTextureImport
{
    private const string Revision = "chef-full-color-v1";

    static ChefTextureImport()
    {
        EditorApplication.delayCall += Repair;
    }

    [MenuItem("Food Survivors/Refresh Chef Textures")]
    public static void Repair()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/Art/PepperFireRight/") &&
                path != "Assets/Art/ChefStanding.png")
                continue;

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.userData == Revision)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                importer.ClearPlatformTextureSettings(platform);
            var settings = importer.GetDefaultPlatformTextureSettings();
            settings.maxTextureSize = 2048;
            settings.format = TextureImporterFormat.RGBA32;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.crunchedCompression = false;
            importer.SetPlatformTextureSettings(settings);
            importer.userData = Revision;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Debug.Log($"Chef texture imported: {path}, {texture.width}x{texture.height}, {texture.format}");
        }
    }
}
