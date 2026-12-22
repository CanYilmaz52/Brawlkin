using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brawlkin.Game;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using ComponentUtility = UnityEditorInternal.ComponentUtility;

namespace Brawlkin.Editor
{
    // Builds a unit's animation clips + controller from its sprites.
    // Sprites: Art/Sprites/Character Sprites/<Name>/<Name>_<State>_<NN>.png
    // A state without its own frames reuses the Idle frames, so Walk/Attack/Hurt/Death
    // work right away as squash-and-stretch motion and pick up real frames once they exist.
    // Optional extra sprites: <Name>_Projectile (thrown in Attack), <Name>_Weapon (held, swung in
    // Attack and spun in Special; same cell as the body, pivot on the grip), <Name>_Slash (swing effect),
    // <Name>_Fist + <Name>_Arm (movable hand: fist in the body's cell with its pivot on the fist, arm = bar
    // that stretches from the shoulder to it), <Name>_Smoke (Special = vanish and reappear).
    // A unit with its own <Name>_Attack drawing snaps into that pose to attack.
    // A close-range unit (Weapon, Fist or Attack drawing) that also has a Projectile gets a separate Throw clip.
    // The prefab also gets the shared unit template: UnitView (play/face/sort + key-moment events),
    // a SortingGroup, a ground shadow, and HitPoint / Overhead / Muzzle anchors for effects and UI.
    public static class UnitAnimationBuilder
    {
        // size of every unit on the arena (sprites are 256px = 1 world unit)
        const float UnitScale = 0.7f;
        const string ShadowSprite = "Assets/_Game/Art/Sprites/Shared/Unit_Shadow.png";
        const string ShadowPath = "Shadow";
        static readonly string[] Units = { "Krakerman", "Ninja", "Samuroach" };
        static readonly Dictionary<string, UnitClass> Classes = new Dictionary<string, UnitClass>
        {
            { "Krakerman", UnitClass.Support },
            { "Samuroach", UnitClass.Fighter },
            { "Ninja", UnitClass.Assassin },
        };
        const string SpriteRoot = "Assets/_Game/Art/Sprites/Character Sprites";
        const string AnimRoot = "Assets/_Game/Art/Animations";
        const string PrefabRoot = "Assets/_Game/Prefabs";
        const string BodyPath = "Body";
        const string CandyPath = "Candy";
        const string WeaponPath = "Body/Weapon";
        const string SlashPath = "Slash";
        const string FistPath = "Body/Fist";
        const string ArmPath = "Body/Arm";
        const string SmokePath = "Smoke";
        const string ThrownPath = "Projectile";
        // offsets from the fist's rest spot (hanging at the hip): the shoulder the arm swings from,
        // the fist held up before a throw, and the fist at the moment it lets go
        static readonly Vector2 ShoulderFromFist = new Vector2(-0.05f, 0.126f);
        static readonly Vector2 RaisedFist = new Vector2(0.06f, 0.362f);
        static readonly Vector2 ThrowingFist = new Vector2(0.23f, 0.112f);
        static readonly EditorCurveBinding SpriteBinding = EditorCurveBinding.PPtrCurve(BodyPath, typeof(SpriteRenderer), "m_Sprite");

        [MenuItem("Brawlkin/Build Unit Animations/Ninja")]
        static void BuildNinja() => Build("Ninja");

        [MenuItem("Brawlkin/Build Unit Animations/Krakerman")]
        static void BuildKrakerman() => Build("Krakerman");

        [MenuItem("Brawlkin/Build Unit Animations/Samuroach")]
        static void BuildSamuroach() => Build("Samuroach");

        [MenuItem("Brawlkin/Build Unit Animations/All Units", false, 0)]
        public static void BuildAll()
        {
            foreach (var unit in Units) Build(unit);
        }

        public static void Build(string unit)
        {
            var frames = LoadFrames(unit);
            if (!frames.ContainsKey("Idle"))
            {
                Debug.LogError($"[{unit}] no {unit}_Idle_XX sprites in {SpriteRoot}/{unit}");
                return;
            }
            Directory.CreateDirectory($"{AnimRoot}/{unit}");

            var clips = new List<AnimationClip>
            {
                Idle(unit, frames),
                Walk(unit, frames),
                Attack(unit, frames),
                Hurt(unit, frames),
                Death(unit, frames),
            };
            if (frames.ContainsKey("Smoke")) clips.Add(SmokeSpecial(unit, frames));
            else if (frames.ContainsKey("Weapon")) clips.Add(Special(unit, frames));
            if (IsMelee(frames) && frames.ContainsKey("Projectile")) clips.Add(Throw(unit, frames));
            var controller = BuildController(unit, clips);
            SetUpPrefab(unit, frames, controller);

            AssetDatabase.SaveAssets();
            Debug.Log($"[{unit}] built {clips.Count} clips: {string.Join(", ", clips.Select(c => c.name))}");
        }

        // --- clips -------------------------------------------------------------

        static AnimationClip Idle(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Idle", true);
            SetSprites(clip, frames["Idle"], 6);
            if (frames["Idle"].Length == 1)
            {
                // a single drawing: breathe instead of flipping frames
                Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.4f, 0.98f, 0.8f, 1f));
                Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.4f, 1.035f, 0.8f, 1f));
                if (frames.ContainsKey("Weapon"))
                    Bind(clip, WeaponPath, typeof(Transform), "localEulerAnglesRaw.z", Curve(0f, 0f, 0.4f, 4f, 0.8f, 0f));
            }
            return Save(clip);
        }

        // two little hops per loop, rocking side to side
        static AnimationClip Walk(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Walk", true);
            SetSprites(clip, FramesFor(frames, "Walk"), 8);
            Set(clip, "m_LocalPosition.y", Hop(0f, 0f, 0.125f, 0.05f, 0.25f, 0f, 0.375f, 0.05f, 0.5f, 0f));
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, -4f, 0.25f, 4f, 0.5f, -4f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1.06f, 0.125f, 0.97f, 0.25f, 1.06f, 0.375f, 0.97f, 0.5f, 1.06f));
            Set(clip, "m_LocalScale.y", Curve(0f, 0.94f, 0.125f, 1.04f, 0.25f, 0.94f, 0.375f, 1.04f, 0.5f, 0.94f));
            return Save(clip);
        }

        // wind up (lean back), throw (lunge forward) at 0.25s, settle.
        // With a <Name>_Projectile sprite the candy shows in hand and flies off in an arc.
        static AnimationClip Attack(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Attack", false);
            SetSprites(clip, FramesFor(frames, "Attack"), 8);
            if (frames.ContainsKey("Weapon"))
            {
                MeleeAttack(clip, frames.ContainsKey("Slash"));
                Events(clip, (0.22f, "OnHit"));
                return Save(clip);
            }
            if (frames.ContainsKey("Attack"))
            {
                PoseAttack(clip, frames);
                Events(clip, (0.12f, "OnHit"));
                return Save(clip);
            }
            Events(clip, (0.25f, frames.ContainsKey("Projectile") ? "OnRelease" : "OnHit"));
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.15f, 8f, 0.25f, -10f, 0.4f, -3f, 0.5f, 0f));
            Set(clip, "m_LocalPosition.x", Curve(0f, 0f, 0.15f, -0.03f, 0.25f, 0.05f, 0.5f, 0f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.15f, 0.95f, 0.25f, 1.08f, 0.5f, 1f));
            Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.15f, 1.05f, 0.25f, 0.93f, 0.5f, 1f));

            if (frames.ContainsKey("Projectile"))
            {
                // grabbed at 0.1s, released at 0.25s, lands ~2.6 units ahead at 0.65s
                Bind(clip, CandyPath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 0f, 0.1f, 1f, 0.65f, 0f));
                Bind(clip, CandyPath, typeof(Transform), "m_LocalPosition.x", Lines(0.1f, 0.22f, 0.15f, 0.14f, 0.25f, 0.32f, 0.65f, 2.6f));
                Bind(clip, CandyPath, typeof(Transform), "m_LocalPosition.y", Curve(0.1f, 0.45f, 0.15f, 0.52f, 0.25f, 0.55f, 0.45f, 1.1f, 0.65f, 0.45f));
                Bind(clip, CandyPath, typeof(Transform), "localEulerAnglesRaw.z", Lines(0.25f, 0f, 0.65f, -540f));
            }
            return Save(clip);
        }

        // weapon raised back, cut down in front (hit lands at 0.22s), recover
        static void MeleeAttack(AnimationClip clip, bool slashEffect)
        {
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.14f, 7f, 0.22f, -12f, 0.36f, -6f, 0.5f, 0f));
            Set(clip, "m_LocalPosition.x", Curve(0f, 0f, 0.14f, -0.04f, 0.22f, 0.1f, 0.36f, 0.08f, 0.5f, 0f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.14f, 0.95f, 0.22f, 1.08f, 0.5f, 1f));
            Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.14f, 1.05f, 0.22f, 0.93f, 0.5f, 1f));
            Bind(clip, WeaponPath, typeof(Transform), "localEulerAnglesRaw.z", Curve(0f, 0f, 0.14f, 35f, 0.22f, -90f, 0.36f, -84f, 0.5f, 0f));

            if (slashEffect)
            {
                Bind(clip, SlashPath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 0f, 0.18f, 1f, 0.36f, 0f));
                Bind(clip, SlashPath, typeof(SpriteRenderer), "m_Color.a", Lines(0.18f, 1f, 0.36f, 0f));
            }
        }

        // spins the weapon in the hand like a fan to deflect: two full turns in half a second
        static AnimationClip Special(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Special", false);
            SetSprites(clip, FramesFor(frames, "Special"), 8);
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.08f, -5f, 0.5f, -5f, 0.6f, 0f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.08f, 1.05f, 0.5f, 1.05f, 0.6f, 1f));
            Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.08f, 0.95f, 0.5f, 0.95f, 0.6f, 1f));
            Bind(clip, WeaponPath, typeof(Transform), "localEulerAnglesRaw.z", Lines(0f, 0f, 0.05f, 0f, 0.55f, -720f, 0.6f, -720f));
            return Save(clip);
        }

        // the unit has its own attack drawing: lean back on the idle frame, snap into the attack pose
        // with a lunge (hit lands at 0.12s), hold it, drop back to idle
        static void PoseAttack(AnimationClip clip, Dictionary<string, Sprite[]> frames)
        {
            var idle = frames["Idle"][0];
            var pose = frames["Attack"];
            var keys = new List<ObjectReferenceKeyframe> { new ObjectReferenceKeyframe { time = 0f, value = idle } };
            for (int i = 0; i < pose.Length; i++)
                keys.Add(new ObjectReferenceKeyframe { time = 0.12f + 0.24f * i / pose.Length, value = pose[i] });
            keys.Add(new ObjectReferenceKeyframe { time = 0.36f, value = idle });
            keys.Add(new ObjectReferenceKeyframe { time = 0.45f, value = idle });
            AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding, keys.ToArray());

            Set(clip, "localEulerAnglesRaw.z", Lines(0f, 0f, 0.11f, 6f, 0.12f, 0f, 0.45f, 0f));
            Set(clip, "m_LocalPosition.x", Lines(0f, 0f, 0.11f, -0.05f, 0.12f, 0.15f, 0.3f, 0.2f, 0.36f, 0.08f, 0.45f, 0f));

            // a fist cut out of the idle drawing is already painted into the attack pose
            if (frames.ContainsKey("Fist"))
                Bind(clip, FistPath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 1f, 0.12f, 0f, 0.36f, 1f, 0.45f, 1f));
        }

        // moves the fist along time / x offset / y offset triples (offsets from its rest spot) and keeps
        // the arm bar aimed and stretched from the shoulder to it, so the arm lifts with the fist.
        // Every component of a moved vector gets a curve, so none of them can fall back to zero.
        static void MoveFist(AnimationClip clip, Dictionary<string, Sprite[]> frames, params float[] timeXY)
        {
            Vector2 rest = Offset(frames, "Fist");
            int count = timeXY.Length / 3;
            float end = timeXY[timeXY.Length - 3];
            var xKeys = new float[count * 2];
            var yKeys = new float[count * 2];
            for (int i = 0; i < count; i++)
            {
                xKeys[i * 2] = yKeys[i * 2] = timeXY[i * 3];
                xKeys[i * 2 + 1] = rest.x + timeXY[i * 3 + 1];
                yKeys[i * 2 + 1] = rest.y + timeXY[i * 3 + 2];
            }
            var x = Curve(xKeys);
            var y = Curve(yKeys);
            Bind(clip, FistPath, typeof(Transform), "m_LocalPosition.x", x);
            Bind(clip, FistPath, typeof(Transform), "m_LocalPosition.y", y);
            Bind(clip, FistPath, typeof(Transform), "m_LocalPosition.z", Hold(0f, end));
            if (!frames.TryGetValue("Arm", out var bar)) return;

            // sample the fist's path densely so the arm never drifts off the fist between keys
            float length = bar[0].rect.width / bar[0].pixelsPerUnit;
            Vector2 shoulder = rest + ShoulderFromFist;
            var angle = new AnimationCurve();
            var stretch = new AnimationCurve();
            int steps = Mathf.CeilToInt(end * 60f);
            float previous = 0f;
            for (int i = 0; i <= steps; i++)
            {
                float time = end * i / steps;
                Vector2 reach = new Vector2(x.Evaluate(time), y.Evaluate(time)) - shoulder;
                float degrees = Mathf.Atan2(reach.y, reach.x) * Mathf.Rad2Deg;
                // stay continuous: never jump a full turn between two samples
                if (i > 0) degrees = previous + Mathf.DeltaAngle(previous, degrees);
                previous = degrees;
                angle.AddKey(time, degrees);
                stretch.AddKey(time, reach.magnitude / length);
            }
            Bind(clip, ArmPath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 1f, end, 0f));
            Bind(clip, ArmPath, typeof(Transform), "localEulerAnglesRaw.z", WithTangents(angle, AnimationUtility.TangentMode.Linear));
            Bind(clip, ArmPath, typeof(Transform), "m_LocalScale.x", WithTangents(stretch, AnimationUtility.TangentMode.Linear));
            Bind(clip, ArmPath, typeof(Transform), "m_LocalScale.y", Hold(1f, end));
            Bind(clip, ArmPath, typeof(Transform), "m_LocalScale.z", Hold(1f, end));
        }

        // a close-range unit's ranged attack: the arm goes up holding the projectile, swings forward and
        // lets go at 0.28s; the projectile then flies straight ahead, spinning
        static AnimationClip Throw(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Throw", false);
            SetSprites(clip, FramesFor(frames, "Throw"), 8);
            // the body stays still while the arm is up (the projectile is not its child), then leans into the throw
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.2f, 0f, 0.28f, -8f, 0.42f, -3f, 0.55f, 0f));
            Set(clip, "m_LocalPosition.x", Curve(0f, 0f, 0.2f, 0f, 0.28f, 0.05f, 0.55f, 0f));

            Vector2 hand = Hand(frames);
            Vector2 raised = hand;
            Vector2 release = hand + new Vector2(0.25f, 0f);
            if (frames.ContainsKey("Fist"))
            {
                MoveFist(clip, frames,
                    0f, 0f, 0f,
                    0.12f, RaisedFist.x, RaisedFist.y,
                    0.2f, RaisedFist.x, RaisedFist.y,
                    0.28f, ThrowingFist.x, ThrowingFist.y,
                    0.42f, 0.16f, 0f,
                    0.55f, 0f, 0f);
                // held in the fingers just above the fist, let go a little ahead of it
                raised = hand + RaisedFist + new Vector2(0.02f, 0.06f);
                release = hand + ThrowingFist + new Vector2(0.1f, 0.03f);
            }
            Bind(clip, ThrownPath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 0f, 0.1f, 1f, 0.6f, 0f));
            Bind(clip, ThrownPath, typeof(Transform), "m_LocalPosition.x", Lines(0.1f, raised.x, 0.2f, raised.x, 0.28f, release.x, 0.6f, release.x + 2.9f));
            Bind(clip, ThrownPath, typeof(Transform), "m_LocalPosition.y", Lines(0.1f, raised.y, 0.2f, raised.y, 0.28f, release.y, 0.6f, release.y));
            Bind(clip, ThrownPath, typeof(Transform), "m_LocalPosition.z", Hold(0f, 0.6f));
            Bind(clip, ThrownPath, typeof(Transform), "localEulerAnglesRaw.z", Lines(0.28f, 0f, 0.6f, -1080f));
            Events(clip, (0.28f, "OnRelease"));
            return Save(clip);
        }

        // vanishes in a puff of smoke and reappears in a second puff.
        // The unit is hidden from 0.12s to 0.4s: game code moves it at 0.3s, when the second puff starts.
        static AnimationClip SmokeSpecial(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Special", false);
            SetSprites(clip, FramesFor(frames, "Special"), 8);
            SetColor(clip, frames, "m_Color.a", Lines(0f, 1f, 0.04f, 1f, 0.12f, 0f, 0.4f, 0f, 0.5f, 1f, 0.65f, 1f));
            var shrink = Curve(0f, 1f, 0.12f, 0.7f, 0.4f, 0.7f, 0.5f, 1.08f, 0.6f, 1f);
            Set(clip, "m_LocalScale.x", shrink);
            Set(clip, "m_LocalScale.y", shrink);

            var puff = Lines(0f, 0.4f, 0.12f, 1.15f, 0.299f, 1.5f, 0.3f, 0.4f, 0.42f, 1.15f, 0.65f, 1.5f);
            Bind(clip, SmokePath, typeof(SpriteRenderer), "m_Enabled", Steps(0f, 1f, 0.65f, 0f));
            Bind(clip, SmokePath, typeof(SpriteRenderer), "m_Color.a", Lines(0f, 1f, 0.15f, 1f, 0.299f, 0f, 0.3f, 1f, 0.45f, 1f, 0.65f, 0f));
            Bind(clip, SmokePath, typeof(Transform), "m_LocalScale.x", puff);
            Bind(clip, SmokePath, typeof(Transform), "m_LocalScale.y", puff);
            Bind(clip, SmokePath, typeof(Transform), "m_LocalScale.z", Hold(1f, 0.65f));
            Events(clip, (0.3f, "OnTeleport"));
            return Save(clip);
        }

        // knocked back with a red flash
        static AnimationClip Hurt(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Hurt", false);
            SetSprites(clip, FramesFor(frames, "Hurt"), 8);
            Set(clip, "m_LocalPosition.x", Curve(0f, 0f, 0.06f, -0.06f, 0.3f, 0f));
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.06f, 12f, 0.3f, 0f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.06f, 0.92f, 0.3f, 1f));
            Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.06f, 1.06f, 0.3f, 1f));
            SetColor(clip, frames, "m_Color.g", Curve(0f, 1f, 0.06f, 0.4f, 0.3f, 1f));
            SetColor(clip, frames, "m_Color.b", Curve(0f, 1f, 0.06f, 0.4f, 0.3f, 1f));
            return Save(clip);
        }

        // small hop, gets squashed flat, fades out (stays on last frame)
        static AnimationClip Death(string unit, Dictionary<string, Sprite[]> frames)
        {
            var clip = NewClip(unit, "Death", false);
            SetSprites(clip, FramesFor(frames, "Death"), 8);
            Set(clip, "m_LocalPosition.y", Curve(0f, 0f, 0.12f, 0.08f, 0.25f, 0f));
            Set(clip, "localEulerAnglesRaw.z", Curve(0f, 0f, 0.12f, 8f, 0.25f, 0f));
            Set(clip, "m_LocalScale.x", Curve(0f, 1f, 0.12f, 0.95f, 0.25f, 1.2f, 0.6f, 1.35f));
            Set(clip, "m_LocalScale.y", Curve(0f, 1f, 0.12f, 1.06f, 0.25f, 0.6f, 0.6f, 0.3f));
            SetColor(clip, frames, "m_Color.a", Curve(0f, 1f, 0.3f, 1f, 0.6f, 0f));
            Events(clip, (0.6f, "OnDeathFinished"));
            return Save(clip);
        }

        // --- helpers -----------------------------------------------------------

        static Dictionary<string, Sprite[]> LoadFrames(string unit)
        {
            return AssetDatabase.FindAssets("t:Sprite", new[] { $"{SpriteRoot}/{unit}" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(s => s != null && s.name.StartsWith(unit + "_"))
                .GroupBy(s => s.name.Split('_')[1])
                .ToDictionary(g => g.Key, g => g.OrderBy(s => s.name).ToArray());
        }

        static Sprite[] FramesFor(Dictionary<string, Sprite[]> frames, string state) =>
            frames.TryGetValue(state, out var own) ? own : frames["Idle"];

        // reuses the existing asset (keeps its GUID) so controllers and prefabs stay linked
        static AnimationClip NewClip(string unit, string state, bool loop)
        {
            string path = $"{AnimRoot}/{unit}/{unit}_{state}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = $"{unit}_{state}" };
                AssetDatabase.CreateAsset(clip, path);
            }
            foreach (var b in AnimationUtility.GetCurveBindings(clip)) AnimationUtility.SetEditorCurve(clip, b, null);
            foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip)) AnimationUtility.SetObjectReferenceCurve(clip, b, null);
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        static AnimationClip Save(AnimationClip clip)
        {
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void SetSprites(AnimationClip clip, Sprite[] sprites, float fps)
        {
            clip.frameRate = fps;
            var keys = sprites.Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToList();
            // hold the last frame for its full duration
            keys.Add(new ObjectReferenceKeyframe { time = sprites.Length / fps, value = sprites[sprites.Length - 1] });
            AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding, keys.ToArray());
        }

        static void Set(AnimationClip clip, string property, AnimationCurve curve) =>
            Bind(clip, BodyPath, typeof(Transform), property, curve);

        // key moments game code listens to through UnitView (receiver methods of the same name)
        static void Events(AnimationClip clip, params (float time, string function)[] events) =>
            AnimationUtility.SetAnimationEvents(clip, events.Select(e => new AnimationEvent { time = e.time, functionName = e.function }).ToArray());

        // tints the body and the parts attached to it (weapon, fist, arm); fading also fades the ground shadow
        static void SetColor(AnimationClip clip, Dictionary<string, Sprite[]> frames, string property, AnimationCurve curve)
        {
            Bind(clip, BodyPath, typeof(SpriteRenderer), property, curve);
            if (property == "m_Color.a") Bind(clip, ShadowPath, typeof(SpriteRenderer), property, curve);
            if (frames.ContainsKey("Weapon")) Bind(clip, WeaponPath, typeof(SpriteRenderer), property, curve);
            if (frames.ContainsKey("Fist")) Bind(clip, FistPath, typeof(SpriteRenderer), property, curve);
            if (frames.ContainsKey("Arm")) Bind(clip, ArmPath, typeof(SpriteRenderer), property, curve);
        }

        // attacks up close, so a projectile is a separate ranged move rather than its Attack
        static bool IsMelee(Dictionary<string, Sprite[]> frames) =>
            frames.ContainsKey("Weapon") || frames.ContainsKey("Fist") || frames.ContainsKey("Attack");

        // part sprites share the body's cell and their pivot marks where they attach,
        // so the pivot offset is the part's position on the body
        static Vector2 Offset(Dictionary<string, Sprite[]> frames, string part)
        {
            var body = frames["Idle"][0];
            return (frames[part][0].pivot - body.pivot) / body.pixelsPerUnit;
        }

        // where a thrown projectile leaves the unit
        static Vector2 Hand(Dictionary<string, Sprite[]> frames) =>
            frames.ContainsKey("Fist") ? Offset(frames, "Fist")
            : frames.ContainsKey("Weapon") ? Offset(frames, "Weapon")
            : new Vector2(0.22f, 0.45f);

        // constant value from 0 to `end`
        static AnimationCurve Hold(float value, float end) => Lines(0f, value, end, value);

        static void Bind(AnimationClip clip, string path, System.Type type, string property, AnimationCurve curve) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);

        static AnimationCurve Lines(params float[] tv) => WithTangents(Curve(tv), AnimationUtility.TangentMode.Linear);

        // on/off values that switch instantly
        static AnimationCurve Steps(params float[] tv) => WithTangents(Curve(tv), AnimationUtility.TangentMode.Constant);

        static AnimationCurve WithTangents(AnimationCurve curve, AnimationUtility.TangentMode mode)
        {
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyBroken(curve, i, true);
                AnimationUtility.SetKeyLeftTangentMode(curve, i, mode);
                AnimationUtility.SetKeyRightTangentMode(curve, i, mode);
            }
            return curve;
        }

        // time/value pairs, smooth tangents
        static AnimationCurve Curve(params float[] tv)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < tv.Length; i += 2) curve.AddKey(tv[i], tv[i + 1]);
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            return curve;
        }

        // like Curve, but keys at value 0 get sharp (linear) tangents: a bounce that snaps off the ground
        static AnimationCurve Hop(params float[] tv)
        {
            var curve = Curve(tv);
            for (int i = 0; i < curve.length; i++)
            {
                if (curve[i].value != 0f) continue;
                AnimationUtility.SetKeyBroken(curve, i, true);
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        static AnimatorController BuildController(string unit, List<AnimationClip> clips)
        {
            string path = $"{AnimRoot}/{unit}/{unit}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;

            foreach (var clip in clips)
            {
                string stateName = clip.name.Substring(unit.Length + 1);
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
                if (state == null) state = machine.AddState(stateName);
                state.motion = clip;
                state.writeDefaultValues = true;
                if (stateName == "Idle") machine.defaultState = state;
            }

            // one-shot moves (Attack, Hurt, Special, Throw) fall back to Idle when they end;
            // Idle/Walk loop, Death holds its last frame
            var idle = machine.defaultState;
            foreach (var child in machine.states)
            {
                var state = child.state;
                foreach (var old in state.transitions) state.RemoveTransition(old);
                if (idle == null || state == idle || state.name == "Walk" || state.name == "Death") continue;
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 1f;
                back.duration = 0f;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        // finds or creates a child sprite drawn `order` steps in front of the body
        static SpriteRenderer Child(Transform parent, string name, Sprite sprite, SpriteRenderer body, int order, Vector2 position)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            child.localPosition = position;
            if (!child.TryGetComponent(out SpriteRenderer renderer)) renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + order;
            return renderer;
        }

        // empty marker transform on the root, made once and moved on every build
        static Transform Anchor(Transform root, string name, Vector2 position)
        {
            var anchor = root.Find(name);
            if (anchor == null)
            {
                anchor = new GameObject(name).transform;
                anchor.SetParent(root, false);
            }
            anchor.localPosition = position;
            return anchor;
        }

        // the drawn (non-transparent) area of a sprite in units around its pivot
        static Rect Extent(Sprite sprite)
        {
            var v = sprite.vertices;
            if (v.Length == 0) return new Rect(-0.5f, 0f, 1f, 1f);
            return Rect.MinMaxRect(v.Min(p => p.x), v.Min(p => p.y), v.Max(p => p.x), v.Max(p => p.y));
        }

        static Sprite LoadShadowSprite()
        {
            if (AssetImporter.GetAtPath(ShadowSprite) is TextureImporter importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSprite);
            if (sprite == null) Debug.LogWarning($"no shadow sprite at {ShadowSprite}, units built without one");
            return sprite;
        }

        // root keeps the Animator (game code moves/flips the root), the sprite lives on a "Body" child
        // so squash/rotate/hop never touches the unit's real position
        static void SetUpPrefab(string unit, Dictionary<string, Sprite[]> frames, AnimatorController controller)
        {
            var firstFrame = frames["Idle"][0];
            string path = $"{PrefabRoot}/{unit}.prefab";
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(unit);
            try
            {
                var body = root.transform.Find(BodyPath);
                if (body == null)
                {
                    body = new GameObject(BodyPath).transform;
                    body.SetParent(root.transform, false);
                }
                // GetComponent returns a "fake null" in the editor, so no ?? here
                if (!body.TryGetComponent(out SpriteRenderer bodyRenderer))
                {
                    bodyRenderer = body.gameObject.AddComponent<SpriteRenderer>();
                    // same sprite material the editor gives a new sprite in this render pipeline
                    var pipeline = GraphicsSettings.currentRenderPipeline;
                    if (pipeline != null && pipeline.default2DMaterial != null) bodyRenderer.sharedMaterial = pipeline.default2DMaterial;
                }
                if (root.TryGetComponent(out SpriteRenderer rootRenderer))
                {
                    ComponentUtility.CopyComponent(rootRenderer);
                    ComponentUtility.PasteComponentValues(bodyRenderer);
                    Object.DestroyImmediate(rootRenderer);
                }
                if (bodyRenderer.sprite == null) bodyRenderer.sprite = firstFrame;
                bodyRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

                // hidden candy next to the body; only the Attack clip shows and moves it
                if (frames.TryGetValue("Projectile", out var projectile))
                {
                    // a melee unit throws it straight in its Throw clip, anyone else lobs it in Attack
                    if (IsMelee(frames)) Child(root.transform, ThrownPath, projectile[0], bodyRenderer, 3, Hand(frames)).enabled = false;
                    else Child(root.transform, CandyPath, projectile[0], bodyRenderer, 1, new Vector2(0.22f, 0.45f)).enabled = false;
                }

                if (frames.TryGetValue("Fist", out var fist))
                {
                    Vector2 hand = Offset(frames, "Fist");
                    Child(body, "Fist", fist[0], bodyRenderer, 2, hand);
                    // hidden arm bar hinged at the shoulder; clips that move the fist show it and aim it at the fist
                    if (frames.TryGetValue("Arm", out var arm))
                        Child(body, "Arm", arm[0], bodyRenderer, 1, hand + ShoulderFromFist).enabled = false;
                }

                // hidden smoke puff over the unit; only the Special clip shows it
                if (frames.TryGetValue("Smoke", out var smoke))
                    Child(root.transform, SmokePath, smoke[0], bodyRenderer, 4, new Vector2(0f, 0.4f)).enabled = false;

                if (frames.TryGetValue("Weapon", out var weapon))
                {
                    Vector2 grip = Offset(frames, "Weapon");
                    Child(body, "Weapon", weapon[0], bodyRenderer, 1, grip);

                    // hidden swing effect in front of the hand; only the Attack clip shows it
                    if (frames.TryGetValue("Slash", out var slash))
                    {
                        var effect = Child(root.transform, SlashPath, slash[0], bodyRenderer, 2, grip + new Vector2(0.36f, 0f));
                        effect.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                        effect.enabled = false;
                    }
                }

                // soft ground shadow under the feet; on the root so hops and squashes leave it on the ground
                Rect extent = Extent(firstFrame);
                var shadowSprite = LoadShadowSprite();
                if (shadowSprite != null)
                {
                    var shadow = Child(root.transform, ShadowPath, shadowSprite, bodyRenderer, -1, new Vector2(0f, 0.01f));
                    float size = extent.width * 0.85f / shadowSprite.bounds.size.x;
                    shadow.transform.localScale = new Vector3(size, size, 1f);
                }

                // a part whose sprite was deleted since the last build goes away with it
                foreach (var part in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (part != null && part != bodyRenderer && part.sprite == null) Object.DestroyImmediate(part.gameObject);

                if (!root.TryGetComponent(out Animator animator)) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                // shared unit template
                root.transform.localScale = new Vector3(UnitScale, UnitScale, 1f);
                if (!root.TryGetComponent(out SortingGroup _)) root.AddComponent<SortingGroup>();
                if (!root.TryGetComponent(out UnitView view)) view = root.AddComponent<UnitView>();
                view.unitClass = Classes.TryGetValue(unit, out var unitClass) ? unitClass : UnitClass.Fighter;
                view.hitPoint = Anchor(root.transform, "HitPoint", new Vector2(0f, extent.center.y));
                view.overhead = Anchor(root.transform, "Overhead", new Vector2(0f, extent.yMax + 0.06f));
                view.muzzle = Anchor(root.transform, "Muzzle", frames.ContainsKey("Projectile") ? Hand(frames) : new Vector2(extent.xMax, extent.center.y));

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }
    }
}
