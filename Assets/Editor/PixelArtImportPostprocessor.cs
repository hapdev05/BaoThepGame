using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Moi anh trong Assets/Art/** (do Tools/AssetPipeline sinh ra) duoc import dung chuan pixel art:
/// Sprite, PPU 16, loc Point, khong nen, khong mipmap, Clamp.
/// Sheet nhan vat trong Assets/Art/Player/ duoc cat san thanh cac khung vuong (cao = chieu cao anh),
/// pivot o giua chan de nhan vat dung thang tren mat dat.
/// Luat ap dung moi lan import -> chinh tay trong Inspector se bi ghi de (sua o day neu can doi chuan).
/// </summary>
public class PixelArtImportPostprocessor : AssetPostprocessor
{
    public const string ArtRoot = "Assets/Art/";
    public const string PlayerRoot = "Assets/Art/Player/";
    public const int PixelsPerUnit = 16;

    public static bool IsArt(string path) =>
        path.Replace('\\', '/').StartsWith(ArtRoot) && path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

    void OnPreprocessTexture()
    {
        if (!IsArt(assetPath))
            return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.sRGBTexture = true;
        importer.isReadable = false;
        importer.maxTextureSize = 4096;

        bool isBackground = assetPath.Contains("/bg_");
        importer.spriteImportMode = isBackground ? SpriteImportMode.Single : SpriteImportMode.Multiple;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        // tile/nen: luoi chu nhat day du (khong ho o Tilemap); nhan vat/quai: luoi bam sat hinh
        settings.spriteMeshType = assetPath.Contains("/Stages/") ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        settings.spriteExtrude = 0;
        importer.SetTextureSettings(settings);

        if (assetPath.Replace('\\', '/').StartsWith(PlayerRoot))
            SliceSquareFrames(importer);
    }

    /// <summary>Cat sheet nam ngang thanh cac khung vuong canh = chieu cao anh, pivot giua chan.</summary>
    void SliceSquareFrames(TextureImporter importer)
    {
        var size = ReadPngSize(assetPath);
        if (size.x <= 0 || size.y <= 0 || size.x % size.y != 0)
            return;

        int frame = size.y;
        int count = size.x / frame;
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        var old = new Dictionary<string, GUID>();
        foreach (var r in provider.GetSpriteRects())
            old[r.name] = r.spriteID;   // giu ID cu -> Animation dang tro toi khung khong bi mat

        string baseName = Path.GetFileNameWithoutExtension(assetPath);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < count; i++)
        {
            string name = $"{baseName}_{i}";
            rects.Add(new SpriteRect
            {
                name = name,
                rect = new Rect(i * frame, 0, frame, frame),
                alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
                spriteID = old.TryGetValue(name, out var id) ? id : GUID.Generate(),
            });
        }
        provider.SetSpriteRects(rects.ToArray());

        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
        {
            var pairs = new List<SpriteNameFileIdPair>();
            foreach (var r in rects)
                pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            nameIds.SetNameFileIdPairs(pairs);
        }
        provider.Apply();
    }

    /// <summary>Doc kich thuoc PNG tu header (IHDR) - texture chua import xong nen chua co width/height.</summary>
    public static Vector2Int ReadPngSize(string path)
    {
        try
        {
            using var fs = File.OpenRead(path);
            var header = new byte[24];
            if (fs.Read(header, 0, 24) < 24)
                return Vector2Int.zero;
            int w = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            int h = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
            return new Vector2Int(w, h);
        }
        catch (IOException)
        {
            return Vector2Int.zero;
        }
    }
}
