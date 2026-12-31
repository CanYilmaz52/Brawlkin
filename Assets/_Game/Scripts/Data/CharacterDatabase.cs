using System.Collections.Generic;
using UnityEngine;
using Brawlkin.Sim;

namespace Brawlkin.Game
{
    [CreateAssetMenu(menuName = "Brawlkin/Character Database", fileName = "CharacterDatabase")]
    public class CharacterDatabase : ScriptableObject
    {
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();

        private Dictionary<int, CharacterDefinition> _lookup;

        public IReadOnlyList<CharacterDefinition> All { get { return characters; } }

        public CharacterDefinition Get(int id)
        {
            if (_lookup == null) BuildLookup();
            CharacterDefinition def;
            if (_lookup.TryGetValue(id, out def)) return def;
            Debug.LogError("CharacterDatabase: " + id + " numarali karakter yok.");
            return null;
        }

        public string NameOf(int id)
        {
            CharacterDefinition def = Get(id);
            return def != null ? def.displayName : "?";
        }

        private void BuildLookup()
        {
            _lookup = new Dictionary<int, CharacterDefinition>();
            for (int i = 0; i < characters.Count; i++)
            {
                CharacterDefinition c = characters[i];
                if (c == null) continue;
                if (_lookup.ContainsKey(c.id))
                    Debug.LogError("CharacterDatabase: " + c.id + "numarasi iki karakterde var: " + c.name);
                else
                {
                    _lookup.Add(c.id, c);
                }
            }
        }

        // Inspector'da bir seyi degistirince listeyi yeniden kur
        private void OnValidate() { _lookup = null; }

#if UNITY_EDITOR
        // Bir kereye mahsus: GDD'deki 8 karakteri dosya olarak olusturur. Sonra Inspector'dan degistirilir.
        [ContextMenu("Seed GDD characters")]
        private void SeedGddCharacters()
        {
            const string folder = "Assets/_Game/Data/Characters";
            System.IO.Directory.CreateDirectory(folder);
            UnityEditor.AssetDatabase.Refresh();

            Seed(folder, 1, "Cinderoo",   ClassType.Mage,     480, 68,  4, 0.80f, 4, 2.4f, 0.05f);
            Seed(folder, 2, "Zaptide",    ClassType.Mage,     430, 74,  3, 0.90f, 4, 2.8f, 0.08f);
            Seed(folder, 3, "Barrelbert", ClassType.Tank,    1050, 38, 22, 0.70f, 1, 1.8f, 0.00f);
            Seed(folder, 4, "Mossjaw",    ClassType.Tank,    1200, 34, 28, 0.60f, 1, 1.6f, 0.00f);
            Seed(folder, 5, "Quillshot",  ClassType.Hunter,   520, 56,  6, 1.10f, 5, 2.2f, 0.15f);
            Seed(folder, 6, "Velvetfang", ClassType.Assassin, 560, 82,  7, 1.25f, 1, 3.6f, 0.25f);
            Seed(folder, 7, "Mellow",     ClassType.Support,  700, 30, 10, 0.80f, 3, 2.0f, 0.00f);
            Seed(folder, 8, "Kazecluck",  ClassType.Warrior,  820, 64, 14, 0.95f, 1, 2.6f, 0.10f);

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
        }

        private void Seed(string folder, int id, string displayName, ClassType cls, int hp, int atk, int arm,
                          float aspd, float range, float ms, float crit)
        {
            string path = folder + "/Char_" + displayName + ".asset";
            var def = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            if (def == null)
            {
                def = CreateInstance<CharacterDefinition>();
                UnityEditor.AssetDatabase.CreateAsset(def, path);
            }
            def.id = id;
            def.displayName = displayName;
            def.classType = cls;
            def.hp = hp; def.atk = atk; def.arm = arm;
            def.attackSpeed = aspd; def.range = range; def.moveSpeed = ms; def.crit = crit;
            UnityEditor.EditorUtility.SetDirty(def);

            if (!characters.Contains(def)) characters.Add(def);
        }
#endif 
    }
}
