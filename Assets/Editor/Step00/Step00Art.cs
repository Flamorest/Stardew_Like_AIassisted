using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace FarmLab.Editor
{
    // All coordinates in slices.json use a top-left origin in original source pixels.
    public static class Step00Art
    {
        public const string ConfigPath = "Assets/Editor/Step00/slices.json";
        [Serializable] public class Catalog { public Sheet[] sheets; }
        [Serializable] public class Sheet { public string file; public int ppu; public Slice[] slices; }
        [Serializable] public class Slice
        {
            public string name, use;
            public int x, y, w, h;
            public float pivotX = .5f, pivotY;
        }

        public static Dictionary<string, Sprite> Import()
        {
            var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(ConfigPath));
            var result = new Dictionary<string, Sprite>();
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            foreach (var sheet in catalog.sheets)
            {
                string path = "Assets/素材/" + sheet.file;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing source: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = sheet.ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);

                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                // Retain any previous user slices and their IDs; update only our named slices.
                var rects = provider.GetSpriteRects().ToList();
                foreach (var slice in sheet.slices)
                {
                    if (slice.x < 0 || slice.y < 0 || slice.x + slice.w > width || slice.y + slice.h > height)
                        throw new InvalidOperationException("Slice out of bounds: " + slice.name);
                    var rect = rects.FirstOrDefault(r => r.name == slice.name);
                    if (rect == null)
                    {
                        rect = new SpriteRect { name = slice.name, spriteID = GUID.Generate() };
                        rects.Add(rect);
                    }
                    rect.rect = new Rect(slice.x, height - slice.y - slice.h, slice.w, slice.h);
                    rect.alignment = SpriteAlignment.Custom;
                    rect.pivot = new Vector2(slice.pivotX, slice.pivotY);
                }
                provider.SetSpriteRects(rects.ToArray());
                var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                provider.Apply();
                importer.SaveAndReimport();
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                foreach (var slice in sheet.slices)
                    result.Add(slice.name, sprites.Single(s => s.name == slice.name));
            }
            return result;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
    }
}
