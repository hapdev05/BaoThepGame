using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Kiem tra asset trong Assets/Art (sinh boi Tools/AssetPipeline) duoc import dung chuan pixel art
/// va dong bo ti le. Chay: Window > General > Test Runner > EditMode > Run All.
/// </summary>
public class PixelArtImportTests
{
    const string ArtRoot = "Assets/Art";
    const int Ppu = 16;          // trung PixelArtImportPostprocessor.PixelsPerUnit va config.PPU (Python)
    const int HeroFrame = 48;    // config.SCALE["hero_frame"]

    static IEnumerable<string> ArtPngPaths()
    {
        if (!AssetDatabase.IsValidFolder(ArtRoot))
            return Enumerable.Empty<string>();
        return AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".png"))
            .OrderBy(p => p);
    }

    static IEnumerable<TestCaseData> ArtCases() =>
        ArtPngPaths().Select(p => new TestCaseData(p).SetName("Import_" + p.Substring(ArtRoot.Length + 1)));

    [Test]
    public void ArtFolderHasAllPipelineOutputs()
    {
        var paths = ArtPngPaths().ToList();
        Assert.That(paths.Count, Is.GreaterThanOrEqualTo(31),
            "Chay `python Tools/AssetPipeline/run_pipeline.py` de sinh asset vao Assets/Art");
        Assert.That(paths, Has.Some.EndsWith("Player/hero_idle.png"));
    }

    [TestCaseSource(nameof(ArtCases))]
    public void ImportSettingsArePixelPerfect(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        Assert.That(imp, Is.Not.Null);
        Assert.That(imp.textureType, Is.EqualTo(TextureImporterType.Sprite), "kieu Sprite");
        Assert.That(imp.spritePixelsPerUnit, Is.EqualTo(Ppu), "PPU dong bo 16");
        Assert.That(imp.filterMode, Is.EqualTo(FilterMode.Point), "loc Point (khong nhoe)");
        Assert.That(imp.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), "khong nen (giu dung mau)");
        Assert.That(imp.mipmapEnabled, Is.False, "khong mipmap");
        Assert.That(imp.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(imp.npotScale, Is.EqualTo(TextureImporterNPOTScale.None), "khong co gian ve luy thua 2");
    }

    [TestCaseSource(nameof(ArtCases))]
    public void AlphaIsBinary(string path)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Assert.That(tex.LoadImage(File.ReadAllBytes(path)), Is.True);
            var px = tex.GetPixels32();
            int partial = px.Count(c => c.a != 0 && c.a != 255);
            Assert.That(partial, Is.Zero, "alpha chi duoc la 0 hoac 255 (vien sac net)");
            Assert.That(px.Any(c => c.a == 255), Is.True, "anh rong");
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    [Test]
    public void HeroSheetIsSlicedIntoFramesWithFeetPivot()
    {
        const string path = ArtRoot + "/Player/hero_idle.png";
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => s.rect.x).ToList();
        Assert.That(sprites.Count, Is.EqualTo(5), "idle co 5 khung");
        foreach (var s in sprites)
        {
            Assert.That(s.rect.width, Is.EqualTo(HeroFrame));
            Assert.That(s.rect.height, Is.EqualTo(HeroFrame));
            Assert.That(s.pivot.x, Is.EqualTo(HeroFrame / 2f).Within(0.01f), "pivot giua");
            Assert.That(s.pivot.y, Is.EqualTo(0f).Within(0.01f), "pivot o chan");
            Assert.That(s.pixelsPerUnit, Is.EqualTo(Ppu));
        }
        // 48px / PPU 16 = 3 don vi Unity
        Assert.That(sprites[0].bounds.size.y, Is.EqualTo(3f).Within(0.001f));
    }

    [Test]
    public void BackgroundsAreSingleSprites()
    {
        foreach (var path in ArtPngPaths().Where(p => Path.GetFileName(p).StartsWith("bg_")))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(imp.spriteImportMode, Is.EqualTo(SpriteImportMode.Single), path);
        }
    }
}
