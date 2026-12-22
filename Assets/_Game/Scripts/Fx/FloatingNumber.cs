using UnityEngine;

namespace Brawlkin.Game
{
    public enum NumberKind { Damage, Crit, Heal }

    // A damage/heal number that pops over a unit, floats up and fades. Made by BattleFx.Number.
    // Glyphs are sprites painted from the Lilita One font (Tools/FxGen/Build-Digits.ps1),
    // near-white so the colour here tints them.
    public class FloatingNumber : MonoBehaviour
    {
        const float Life = 0.9f;
        const float Rise = 0.45f;          // world units over its life
        const float GlyphOverlap = 0.18f;  // of the glyph height: outlines tuck into each other

        SpriteRenderer[] glyphs;
        Color color;
        Vector3 start;
        Vector3 drift;
        float size;
        float pop;
        float time;

        // glyphSet: 0-9, then minus, then plus
        public static FloatingNumber Spawn(Sprite[] glyphSet, int amount, NumberKind kind, Vector3 at, float height, int order)
        {
            string text = (kind == NumberKind.Heal ? "+" : "-") + Mathf.Abs(amount);
            var go = new GameObject($"Number {text}");
            var number = go.AddComponent<FloatingNumber>();
            number.color = kind == NumberKind.Heal ? new Color(0.45f, 1f, 0.45f)
                         : kind == NumberKind.Crit ? new Color(1f, 0.62f, 0.18f)
                         : new Color(1f, 0.97f, 0.88f);
            number.pop = kind == NumberKind.Crit ? 1.6f : 1.25f;
            float glyphHeight = glyphSet[0].bounds.size.y;
            number.size = height * (kind == NumberKind.Crit ? 1.35f : 1f) / glyphHeight;
            number.start = at;
            number.drift = new Vector3(Random.Range(-0.18f, 0.18f), 0f, 0f);

            // lay the glyphs out side by side, centred
            number.glyphs = new SpriteRenderer[text.Length];
            float overlap = glyphHeight * GlyphOverlap;
            float width = overlap;   // = sum of glyph widths minus one overlap per gap
            foreach (char c in text) width += Glyph(glyphSet, c).bounds.size.x - overlap;
            float x = -width / 2f - overlap;
            for (int i = 0; i < text.Length; i++)
            {
                var sprite = Glyph(glyphSet, text[i]);
                var part = new GameObject(text[i].ToString()).AddComponent<SpriteRenderer>();
                part.transform.SetParent(go.transform, false);
                float w = sprite.bounds.size.x;
                part.transform.localPosition = new Vector3(x + overlap + w / 2f, 0f, 0f);
                x += w - overlap;
                part.sprite = sprite;
                part.color = number.color;
                part.sortingOrder = order + i;   // later glyphs over earlier ones' outlines
                number.glyphs[i] = part;
            }
            go.transform.position = at;
            number.Update();
            return number;
        }

        static Sprite Glyph(Sprite[] set, char c) => c == '-' ? set[10] : c == '+' ? set[11] : set[c - '0'];

        void Update()
        {
            time += Time.deltaTime;
            float k = time / Life;
            if (k >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            // pop in big, settle, then shrink a little while fading
            float scale = time < 0.08f ? Mathf.Lerp(0.3f, pop, time / 0.08f)
                        : time < 0.2f ? Mathf.Lerp(pop, 1f, (time - 0.08f) / 0.12f)
                        : Mathf.Lerp(1f, 0.85f, (k - 0.2f / Life) / (1f - 0.2f / Life));
            transform.localScale = Vector3.one * (size * scale);
            float up = 1f - (1f - k) * (1f - k);
            transform.position = start + Vector3.up * (Rise * up) + drift * k;
            float alpha = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
            foreach (var g in glyphs)
            {
                var c = color;
                c.a = alpha;
                g.color = c;
            }
        }
    }
}
