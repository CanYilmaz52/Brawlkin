using UnityEngine;

namespace Brawlkin.Game
{
    // Plays a flipbook once and removes itself. Built by Brawlkin > Build Effects.
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFx : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 30f;
        [Tooltip("Random spin on spawn so repeated effects don't look stamped.")]
        public bool randomRotation;

        SpriteRenderer spriteRenderer;
        float time;

        public float Duration => frames.Length / fps;

        void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        void OnEnable()
        {
            time = 0f;
            if (frames.Length > 0) spriteRenderer.sprite = frames[0];
            if (randomRotation) transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        void Update()
        {
            time += Time.deltaTime;
            int frame = (int)(time * fps);
            if (frame >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }
            spriteRenderer.sprite = frames[frame];
        }
    }
}
