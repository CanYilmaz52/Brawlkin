using UnityEngine;
using Brawlkin.Sim;

namespace Brawlkin.Game
{
    [CreateAssetMenu(menuName = "Brawlkin/Character", fileName = "Character_New")]
    public class CharacterDefinition : ScriptableObject
    {
        [Header("Kimlik")]
        [Tooltip("Sim'in kullandigi benzersiz numara. Kayitli takimlar bu numarayi saklar, oyuna girdikten sonra degistirme.")]
        public int id;
        public string displayName;

        [Header("Sinif ve Statlar")]
        public ClassType classType;
        public int hp = 500;
        public int atk = 50;
        public int arm = 10;
        [Tooltip("Saniyedeki saldiri sayisi")]
        public float attackSpeed = 1f;
        [Tooltip("Kare cinsinden")]
        public float range = 1f;
        [Tooltip("Kare / saniye")]
        public float moveSpeed = 2f;
        [Range(0f, 1f)]
        public float crit = 0.05f;

        [Header("Gorsel")]
        public GameObject prefab;
        public Sprite cardArt;

        public UnitStats ToStats()
        {
            return new UnitStats
            {
                Class = classType,
                Hp = hp,
                Atk = atk,
                Arm = arm,
                AttackSpeed = attackSpeed,
                Range = range,
                MoveSpeed = moveSpeed,
                Crit = crit
            };
        }
    
    }
}
