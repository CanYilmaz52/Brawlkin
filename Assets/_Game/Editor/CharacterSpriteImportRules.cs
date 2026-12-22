using UnityEditor;

namespace Brawlkin.Editor
{
    // Unit sprites are drawn at about half their 256px size on a phone. Without mipmaps that
    // shrink makes them jagged and shimmery, so every sprite in Character Sprites gets mipmaps.
    class CharacterSpriteImportRules : AssetPostprocessor
    {
        const string Folder = "Assets/_Game/Art/Sprites/Character Sprites/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.mipmapEnabled = true;
        }
    }
}
