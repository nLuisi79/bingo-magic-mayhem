using BingoMagicMayhem.Cosmetics;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Profile cosmetics showed placeholder text because their art imported as plain textures (Resources.Load<Sprite> = null).
public sealed class CosmeticArtImportTests
{
    [Test]
    public void ImportRuleCoversOnlyTheCosmeticFolder()
    {
        Assert.IsTrue(CosmeticSpriteImport.AppliesTo("Assets/Resources/cosmetics/avatars/a.png"));
        Assert.IsTrue(CosmeticSpriteImport.AppliesTo("Assets\\Resources\\cosmetics\\frames\\f.png"));
        Assert.IsFalse(CosmeticSpriteImport.AppliesTo("Assets/Resources/prototype/ui/x.png"));
        Assert.IsFalse(CosmeticSpriteImport.AppliesTo(null));
    }

    [Test]
    public void EveryCosmeticImageImportsAsASprite()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/cosmetics" });
        Assert.IsNotEmpty(guids, "expected the starter avatar/frame art");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
        }
    }

    [Test]
    public void EveryCosmeticThePlayerCanPickHasArt()
    {
        var resolver = new ResourcesCosmeticSpriteResolver();
        foreach (var definitions in new[] { CosmeticCatalog.Avatars, CosmeticCatalog.Frames, CosmeticCatalog.Daubers, CosmeticCatalog.Backgrounds })
        {
            var selectable = CosmeticCatalog.Selectable(definitions);
            Assert.GreaterOrEqual(selectable.Count, 3);
            Assert.AreSame(definitions[0], selectable[0], "the starting choice stays first");
            foreach (CosmeticDefinition definition in selectable)
            {
                Assert.IsNotNull(resolver.Load(definition.PrimaryAssetKey), definition.DisplayName);
            }
        }
    }

    [Test]
    public void StarterArtLoadsThroughTheResolver()
    {
        var resolver = new ResourcesCosmeticSpriteResolver();
        Assert.IsNotNull(resolver.Load("cosmetics/avatars/avatar_moon_witch_v001"));
        Assert.IsNotNull(resolver.Load("cosmetics/frames/frame_plain_gold_v001"));
        Assert.IsNull(resolver.Load(""));
    }
}
