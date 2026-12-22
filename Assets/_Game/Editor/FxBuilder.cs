using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brawlkin.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Brawlkin.Editor
{
    // Brawlkin > Build Effects: turns every flipbook in Art/Fx/<Effect>/Fx_<Effect>_NN.png
    // (painted by Tools/FxGen) into a prefab Prefabs/Fx/Fx_<Effect>.prefab with a SpriteFx player.
    public static class FxBuilder
    {
        const string ArtRoot = "Assets/_Game/Art/Fx";
        const string PrefabRoot = "Assets/_Game/Prefabs/Fx";
        const float PixelsPerUnit = 256f;   // a 256px cell = 1 world unit; BattleFx scales it

        // playback per effect; anything not listed plays at 24 fps
        static readonly Dictionary<string, (float fps, bool randomRotation)> Playback = new Dictionary<string, (float, bool)>
        {
            { "Hit", (30f, true) },
            { "Death", (18f, false) },
        };

        [MenuItem("Brawlkin/Build Effects")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();   // picks up frames FxGen just wrote
            if (!AssetDatabase.IsValidFolder(ArtRoot))
            {
                Debug.LogError($"[Fx] no {ArtRoot}: run Tools/FxGen/Build-Fx.ps1 first");
                return;
            }
            Directory.CreateDirectory(PrefabRoot);
            foreach (var folder in AssetDatabase.GetSubFolders(ArtRoot)) Build(Path.GetFileName(folder));
            AssetDatabase.SaveAssets();
        }

        // damage-number glyphs painted by Tools/FxGen/Build-Digits.ps1: 0-9, minus, plus
        const string DigitsRoot = "Assets/_Game/Art/Fonts/DamageDigits";
        static readonly string[] DigitNames = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "minus", "plus" };

        public static Sprite[] LoadDigits()
        {
            var sprites = new Sprite[DigitNames.Length];
            for (int i = 0; i < DigitNames.Length; i++)
            {
                string path = $"{DigitsRoot}/Digit_{DigitNames[i]}.png";
                if (AssetImporter.GetAtPath(path) == null)
                {
                    Debug.LogWarning($"[Fx] missing {path}: run Tools/FxGen/Build-Digits.ps1");
                    return null;
                }
                ImportAsSprite(path);
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return sprites;
        }

        public static SpriteFx Load(string effect) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/Fx_{effect}.prefab")?.GetComponent<SpriteFx>();

        static void Build(string effect)
        {
            string folder = $"{ArtRoot}/{effect}";
            var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileName(p).StartsWith($"Fx_{effect}_"))
                .OrderBy(p => p)
                .ToList();
            if (paths.Count == 0) return;

            foreach (var path in paths) ImportAsSprite(path);
            var frames = paths.Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s => s != null).ToArray();

            var go = new GameObject($"Fx_{effect}");
            try
            {
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = frames[0];
                var pipeline = GraphicsSettings.currentRenderPipeline;
                if (pipeline != null && pipeline.default2DMaterial != null) renderer.sharedMaterial = pipeline.default2DMaterial;
                var fx = go.AddComponent<SpriteFx>();
                fx.frames = frames;
                var (fps, spin) = Playback.TryGetValue(effect, out var p) ? p : (24f, false);
                fx.fps = fps;
                fx.randomRotation = spin;
                PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabRoot}/Fx_{effect}.prefab");
                Debug.Log($"[Fx] {effect}: {frames.Length} frames at {fps} fps");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static void ImportAsSprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool changed = importer.textureType != TextureImporterType.Sprite
                           || importer.spriteImportMode != SpriteImportMode.Single
                           || !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
                           || !importer.mipmapEnabled;
            if (!changed) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
