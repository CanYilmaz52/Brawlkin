using Brawlkin.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Brawlkin.Editor
{
    // Brawlkin > Build Arena Mockup: makes the test scene Scenes/Arena_Mockup.unity with the
    // arena background, a portrait camera and the existing units in their start formation
    // (blue team at the bottom, red team on top).
    // Battle_Scene is not touched. Set the Game view to 1080x1920 (portrait) to see it as on a phone.
    public static class ArenaMockupBuilder
    {
        const string ArenaSprite = "Assets/_Game/Art/Arena/Arena_Main.png";
        const string PrefabRoot = "Assets/_Game/Prefabs";
        const string ScenePath = "Assets/_Game/Scenes/Arena_Mockup.unity";
        const float ArenaHeight = 10f;   // world units; camera orthographic size 5
        static readonly Color Backdrop = new Color32(0x1A, 0x12, 0x20, 0xFF);

        // Blue team at the bottom; the red team on top mirrors y.
        // Front row (near the halfway line) = fighters/tanks, back row = ranged/support.
        static readonly (string unit, float x, float y)[] Formation =
        {
            ("Samuroach", -1.3f, -1.3f),
            ("Ninja", 0f, -1.3f),
            ("Samuroach", 1.3f, -1.3f),
            ("Krakerman", -0.65f, -2.4f),
            ("Krakerman", 0.65f, -2.4f),
        };

        [MenuItem("Brawlkin/Build Arena Mockup")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var sprite = ImportArenaSprite();
            if (sprite == null) return;

            // units made before the shared template get rebuilt once
            foreach (var (unit, _, _) in Formation)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{unit}.prefab");
                if (prefab != null && prefab.GetComponent<UnitView>() == null) UnitAnimationBuilder.Build(unit);
            }
            if (FxBuilder.Load("Hit") == null || FxBuilder.Load("Death") == null) FxBuilder.BuildAll();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ArenaHeight / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ArenaCameraFit>();

            var arena = new GameObject("Arena");
            var bg = arena.AddComponent<SpriteRenderer>();
            bg.sprite = sprite;
            bg.sortingOrder = -1000;

            var units = new GameObject("Units").transform;
            foreach (var (unit, x, y) in Formation)
            {
                // sprites only face sideways: blue starts facing right, red facing left
                Spawn(unit, new Vector2(x, y), +1, units, "Blue");
                Spawn(unit, new Vector2(x, -y), -1, units, "Red");
            }

            // effects + a fake fight to watch them in Play mode
            var fx = new GameObject("BattleFx").AddComponent<BattleFx>();
            fx.hit = FxBuilder.Load("Hit");
            fx.death = FxBuilder.Load("Death");
            fx.digits = FxBuilder.LoadDigits();
            new GameObject("BattleDemo").AddComponent<BattleDemo>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = arena;
            Debug.Log($"[Arena] built {ScenePath}. Set the Game view to 1080x1920 (portrait).");
        }

        static Sprite ImportArenaSprite()
        {
            var importer = AssetImporter.GetAtPath(ArenaSprite) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[Arena] missing {ArenaSprite}");
                return null;
            }
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = height / ArenaHeight;   // art fills exactly 10 units tall
            importer.mipmapEnabled = true;    // stays clean when drawn smaller on low-res phones
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 4096;   // the art is 1440x2560
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArenaSprite);
        }

        static void Spawn(string unit, Vector2 pos, int facing, Transform parent, string team)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{unit}.prefab");
            if (prefab == null)
            {
                Debug.LogWarning($"[Arena] no prefab {PrefabRoot}/{unit}.prefab, skipped");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"{team}_{unit}";
            go.transform.position = pos;
            // size, sorting and facing come from the unit template (UnitAnimationBuilder)
            var view = go.GetComponent<UnitView>();
            if (view == null)
            {
                Debug.LogWarning($"[Arena] {unit} has no UnitView yet: run Brawlkin > Build Unit Animations > All Units first");
                return;
            }
            view.Face(facing);
            // edit-time order; at runtime UnitView keeps it updated as the unit moves
            go.GetComponent<SortingGroup>().sortingOrder = UnitView.SortOrderFor(pos.y);
        }
    }
}
