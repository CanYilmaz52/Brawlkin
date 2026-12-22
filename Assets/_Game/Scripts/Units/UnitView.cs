using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Brawlkin.Game
{
    public enum UnitClass { Fighter, Tank, Mage, Support, Marksman, Assassin }

    public enum UnitAnim { Idle, Walk, Attack, Hurt, Death, Special, Throw }

    // The visual side of a unit: plays its clips, faces left/right, keeps itself sorted by height
    // on screen, and tells game code when an animation reaches its key moment.
    // Built by Brawlkin > Build Unit Animations; anchors are filled in by that tool.
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(SortingGroup))]
    public class UnitView : MonoBehaviour
    {
        public UnitClass unitClass;

        [Header("Anchors (set by the build tool)")]
        [Tooltip("Middle of the body: hit sparks land here, projectiles aim here.")]
        public Transform hitPoint;
        [Tooltip("Just above the head: health bar and damage numbers.")]
        public Transform overhead;
        [Tooltip("Where this unit's projectiles leave from.")]
        public Transform muzzle;

        // Raised from animation events at the key frame of each clip.
        public event Action Hit;            // melee blow connects (Attack)
        public event Action Released;       // projectile leaves the hand (ranged Attack, Throw)
        public event Action Teleported;     // vanished, move the unit now (smoke Special)
        public event Action DeathFinished;  // death clip done, safe to remove

        Animator animator;
        SortingGroup sortingGroup;

        public int Facing => transform.localScale.x < 0 ? -1 : 1;

        // world height from the feet to just above the head
        public float Height => overhead != null ? overhead.position.y - transform.position.y : 0.7f;

        void Awake()
        {
            animator = GetComponent<Animator>();
            sortingGroup = GetComponent<SortingGroup>();
        }

        void LateUpdate() => sortingGroup.sortingOrder = SortOrderFor(transform.position.y);

        // lower on screen = closer to the camera = drawn in front
        public static int SortOrderFor(float y) => Mathf.RoundToInt(-y * 100f);

        public bool Has(UnitAnim anim) => animator.HasState(0, Animator.StringToHash(anim.ToString()));

        // One-shot clips (Attack, Hurt, Special, Throw) fall back to Idle by themselves; Death stays on its last frame.
        public void Play(UnitAnim anim)
        {
            if (Has(anim)) animator.Play(anim.ToString(), 0, 0f);
        }

        // 1 = right, -1 = left. Sprites are drawn facing right.
        public void Face(int direction)
        {
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (direction < 0 ? -1 : 1);
            transform.localScale = s;
        }

        public void FaceTowards(Vector3 target)
        {
            float dx = target.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f) Face(dx > 0 ? 1 : -1);
        }

        // --- animation event receivers (names are used by the build tool) ---
        void OnHit() => Hit?.Invoke();
        void OnRelease() => Released?.Invoke();
        void OnTeleport() => Teleported?.Invoke();
        void OnDeathFinished() => DeathFinished?.Invoke();
    }
}
