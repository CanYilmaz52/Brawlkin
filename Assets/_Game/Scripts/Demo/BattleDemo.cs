using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Brawlkin.Game
{
    // A fake fight for looking at animations and effects in Play mode (Arena_Mockup scene).
    // Not game logic: no movement, no real stats. Units below the halfway line are blue, above are red.
    // Every beat a random living unit attacks the nearest enemy; the blow lands on the clip's
    // key moment (UnitView.Hit / Released), so effects line up with the animation.
    public class BattleDemo : MonoBehaviour
    {
        [Tooltip("Seconds between attacks.")]
        public float beat = 0.45f;
        [Tooltip("Hits a unit takes before it dies.")]
        public Vector2Int hitsToKill = new Vector2Int(3, 6);
        [Tooltip("Flight time for thrown things until real projectiles exist.")]
        public float projectileTime = 0.3f;

        class Fighter
        {
            public UnitView view;
            public bool blue;
            public int hp;
            public Fighter target;
            public bool Alive => hp > 0;
        }

        readonly List<Fighter> fighters = new List<Fighter>();

        IEnumerator Start()
        {
            foreach (var view in FindObjectsByType<UnitView>(FindObjectsSortMode.None))
            {
                var f = new Fighter { view = view, blue = view.transform.position.y < 0f };
                view.Hit += () => Land(f);
                view.Released += () => StartCoroutine(LandLater(f, projectileTime));
                fighters.Add(f);
            }
            if (fighters.Count == 0) yield break;

            while (true)
            {
                // new round: everyone back on their feet, facing the other side
                foreach (var f in fighters)
                {
                    f.hp = Random.Range(hitsToKill.x, hitsToKill.y + 1);
                    f.view.Face(f.blue ? 1 : -1);
                    f.view.Play(UnitAnim.Idle);
                }
                yield return new WaitForSeconds(1f);

                while (fighters.Any(f => f.Alive && f.blue) && fighters.Any(f => f.Alive && !f.blue))
                {
                    var attacker = Pick(fighters.Where(f => f.Alive));
                    attacker.target = Nearest(attacker);
                    attacker.view.FaceTowards(attacker.target.view.transform.position);
                    attacker.view.Play(UnitAnim.Attack);
                    yield return new WaitForSeconds(beat * Random.Range(0.7f, 1.3f));
                }

                // round over: the winners show off their special, then go again
                yield return new WaitForSeconds(0.8f);
                foreach (var f in fighters.Where(f => f.Alive)) f.view.Play(UnitAnim.Special);
                yield return new WaitForSeconds(2f);
            }
        }

        IEnumerator LandLater(Fighter attacker, float delay)
        {
            var target = attacker.target;
            yield return new WaitForSeconds(delay);
            Land(attacker, target);
        }

        void Land(Fighter attacker) => Land(attacker, attacker.target);

        void Land(Fighter attacker, Fighter target)
        {
            if (target == null || !target.Alive || !attacker.Alive) return;
            var fx = BattleFx.Instance;

            // supports sometimes heal the most hurt ally instead of hitting
            if (attacker.view.unitClass == UnitClass.Support && Random.value < 0.35f)
            {
                var ally = fighters.Where(f => f.Alive && f.blue == attacker.blue).OrderBy(f => f.hp).First();
                ally.hp++;
                fx?.Number(ally.view, Random.Range(30, 60), NumberKind.Heal);
                return;
            }

            target.hp--;
            bool crit = Random.value < 0.15f;
            fx?.Hit(target.view);
            fx?.Number(target.view, crit ? Random.Range(220, 360) : Random.Range(60, 150), crit ? NumberKind.Crit : NumberKind.Damage);
            if (target.Alive)
            {
                target.view.Play(UnitAnim.Hurt);
                return;
            }
            target.view.Play(UnitAnim.Death);
            BattleFx.Instance?.Death(target.view);
        }

        Fighter Nearest(Fighter from) =>
            fighters.Where(f => f.Alive && f.blue != from.blue)
                .OrderBy(f => (f.view.transform.position - from.view.transform.position).sqrMagnitude)
                .First();

        static Fighter Pick(IEnumerable<Fighter> list)
        {
            var all = list.ToList();
            return all[Random.Range(0, all.Count)];
        }
    }
}
