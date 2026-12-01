using UnityEditor;

// Cosmetic art (avatars, frames, dauber icons/marks) is loaded with Resources.Load<Sprite> by
// ResourcesCosmeticSpriteResolver. Images dropped into Assets/Resources/cosmetics/ default to plain textures,
// which that load can't find, so the profile showed placeholder text instead of the art. This forces the
// right import settings for anything in that folder.
public sealed class CosmeticSpriteImport : AssetPostprocessor
{
    public const string CosmeticFolder = "Assets/Resources/cosmetics/";

    public static bool AppliesTo(string assetPath)
    {
        return !string.IsNullOrEmpty(assetPath)
            && assetPath.Replace('\\', '/').StartsWith(CosmeticFolder, System.StringComparison.OrdinalIgnoreCase);
    }

    private void OnPreprocessTexture()
    {
        if (!AppliesTo(assetPath))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
    }
}
