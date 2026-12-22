using System.Collections;
using UnityEngine;

namespace Brawlkin.Game
{
    // One per battle scene. Game code calls these when the simulation reports a hit or a death;
    // the effects themselves are flipbook prefabs made by Brawlkin > Build Effects.
    public class BattleFx : MonoBehaviour
    {
        public static BattleFx Instance { get; private set; }

        public SpriteFx hit;
        public SpriteFx death;

        [Tooltip("World size of the hit spark (the flipbook cell is 1 unit).")]
        public float hitSize = 0.55f;
        [Tooltip("Death cloud size relative to the unit's height.")]
        public float deathSize = 1.15f;
        [Tooltip("Seconds into the death clip when the cloud pops (the body is squashed by then).")]
        public float deathDelay = 0.18f;

        [Header("Damage numbers")]
        [Tooltip("Glyph sprites: 0-9, then minus, then plus (Art/Fonts/DamageDigits).")]
        public Sprite[] digits;
        [Tooltip("World height of a normal number; crits are bigger.")]
        public float numberHeight = 0.26f;

        // drawn above every unit (units sort between about -500 and 500)
        const int OverUnits = 2000;
        const int Numbers = 2100;

        // a number pops just above the unit's head
        public void Number(UnitView unit, int amount, NumberKind kind)
        {
            if (digits == null || digits.Length < 12 || unit == null) return;
            FloatingNumber.Spawn(digits, amount, kind, unit.overhead.position + Vector3.up * 0.05f, numberHeight, Numbers);
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        // a blow lands on `target`
        public void Hit(UnitView target)
        {
            if (hit == null || target == null) return;
            // a little scatter so a flurry of hits doesn't stack on one spot
            Vector3 at = target.hitPoint.position + (Vector3)(Random.insideUnitCircle * 0.06f);
            Spawn(hit, at, hitSize, OverUnits);
        }

        // `unit` just started its Death clip
        public void Death(UnitView unit)
        {
            if (death == null || unit == null) return;
            StartCoroutine(DeathCloud(unit.hitPoint.position, unit.Height, UnitView.SortOrderFor(unit.transform.position.y) + 1));
        }

        IEnumerator DeathCloud(Vector3 at, float height, int order)
        {
            yield return new WaitForSeconds(deathDelay);
            Spawn(death, at, height * deathSize, order);
        }

        static SpriteFx Spawn(SpriteFx prefab, Vector3 at, float size, int order)
        {
            var fx = Instantiate(prefab, at, Quaternion.identity);
            fx.transform.localScale = new Vector3(size, size, 1f);
            fx.GetComponent<SpriteRenderer>().sortingOrder = order;
            return fx;
        }
    }
}
