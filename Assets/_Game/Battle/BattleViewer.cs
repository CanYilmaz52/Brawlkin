using System.Collections.Generic;
using UnityEngine;
using Brawlkin.Sim;

namespace Brawlkin.Game
{
    // Simulation'ı çalıştırıp olayları renkli karelere döker. Sim görseli bilmez, bu sınıf Sim'i okur.
    public class BattleViewer : MonoBehaviour
    {
        [SerializeField] private uint seed = 777;
        [SerializeField] private float speed = 1f;
        [SerializeField] private CharacterDatabase database;

        private class UnitView
        {
            public Transform Root;
            public SpriteRenderer Body;
            public Transform HpFill;
            public Color BaseColor;
            public Vec2 Prev;
            public float Flash;
            public float Punch;
            public float HealFlash;
        }

        private const float BodySize = 0.8f;

        private Simulation _sim;
        private UnitView[] _views;
        private readonly List<SimEvent> _events = new List<SimEvent>(256);
        private float _acc;
        private Sprite _square;
        private Material _mat;
        private Camera _cam;
        private GUIStyle _nameStyle;
        private GUIStyle _infoStyle;

        private void Start()
        {
            if (database == null)
            {
                Debug.LogError("BattleViewer: Database alani bos, CharacterDatabase assetini ata.");
                enabled = false;
                return;
            }
            TestRoster.Database = database;
            _square = MakeSquareSprite();
            SetupCamera();
            StartBattle();
        }

        private void StartBattle()
        {
            if (_views != null)
                for (int i = 0; i < _views.Length; i++)
                    if (_views[i].Root != null) Destroy(_views[i].Root.gameObject);

            var state = TestRoster.CreateDefaultBattle(seed);
            _sim = new Simulation(state);
            _acc = 0f;

            var units = state.Units;
            _views = new UnitView[units.Count];
            for (int i = 0; i < units.Count; i++)
                _views[i] = CreateView(units[i]);
        }

        private void Update()
        {
            float dt = Time.deltaTime * speed;

            if (!_sim.IsFinished)
            {
                _acc += dt;
                int guard = 0;
                while (_acc >= SimConfig.TickDuration && !_sim.IsFinished && guard++ < 20)
                {
                    _acc -= SimConfig.TickDuration;
                    SnapshotPrev();
                    _events.Clear();
                    _sim.Step(_events);
                    ApplyEvents();
                }
            }

            float alpha = _sim.IsFinished ? 1f : Mathf.Clamp01(_acc / SimConfig.TickDuration);
            UpdateViews(alpha, dt);
        }

        private void SnapshotPrev()
        {
            var units = _sim.State.Units;
            for (int i = 0; i < units.Count; i++) _views[i].Prev = units[i].Pos;
        }

        private void ApplyEvents()
        {
            var units = _sim.State.Units;
            for (int i = 0; i < _events.Count; i++)
            {
                SimEvent e = _events[i];
                switch (e.Type)
                {
                    case SimEventType.Attack:
                        _views[e.TargetId].Flash = 1f;
                        _views[e.SourceId].Punch = e.IsCrit ? 1.6f : 1f;
                        break;
                    case SimEventType.Splash:
                        _views[e.TargetId].Flash = 1f;
                        break;
                    case SimEventType.Heal:
                        _views[e.TargetId].HealFlash = 1f;
                        break;
                    case SimEventType.Teleport:
                        Vec2 p = units[e.TargetId].Pos;
                        _views[e.TargetId].Prev = p;
                        _views[e.TargetId].Root.position = new Vector3(p.X, p.Y, 0f);
                        break;
                    case SimEventType.Death:
                        _views[e.TargetId].Root.gameObject.SetActive(false);
                        break;
                }
            }
        }

        private void SkipToEnd()
        {
            while (!_sim.IsFinished)
            {
                _events.Clear();
                _sim.Step(_events);
                ApplyEvents();
            }
        }

        private void UpdateViews(float alpha, float dt)
        {
            var units = _sim.State.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                UnitView v = _views[i];
                if (!u.IsAlive) continue;

                Vector2 a = new Vector2(v.Prev.X, v.Prev.Y);
                Vector2 b = new Vector2(u.Pos.X, u.Pos.Y);
                Vector2 p = Vector2.Lerp(a, b, alpha);
                v.Root.position = new Vector3(p.x, p.y, 0f);

                v.Flash = Mathf.MoveTowards(v.Flash, 0f, dt * 6f);
                v.Punch = Mathf.MoveTowards(v.Punch, 0f, dt * 5f);
                v.HealFlash = Mathf.MoveTowards(v.HealFlash, 0f, dt * 3f);
                Color c = Color.Lerp(v.BaseColor, Color.white, v.Flash);
                v.Body.color = Color.Lerp(c, new Color(0.3f, 1f, 0.4f), v.HealFlash * 0.7f);                v.Body.transform.localScale = Vector3.one * BodySize * (1f + 0.25f * v.Punch);

                float frac = u.Hp / (float)u.MaxHp;
                float w = 0.76f * frac;
                v.HpFill.localPosition = new Vector3(-0.38f + w * 0.5f, 0.6f, 0f);
                v.HpFill.localScale = new Vector3(w, 0.08f, 1f);
            }
        }

        // ---- Görünüm kurulumu ----

        private UnitView CreateView(Unit u)
        {
            var root = new GameObject("Unit_" + u.Id + "_" + TestRoster.Name(u.CharacterId));
            root.transform.SetParent(transform, false);

            var v = new UnitView();
            v.Root = root.transform;
            v.Prev = u.Pos;
            v.Root.position = new Vector3(u.Pos.X, u.Pos.Y, 0f);

            v.Body = MakeSprite(root.transform, "Body", ClassColor(u.Class), 2);
            v.Body.transform.localScale = Vector3.one * BodySize;
            v.BaseColor = v.Body.color;

            Color teamColor = u.Team == TeamSide.Player
                ? new Color(0.2f, 0.5f, 1f) : new Color(1f, 0.85f, 0.1f);
            var marker = MakeSprite(root.transform, "TeamMarker", teamColor, 2);
            marker.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            marker.transform.localScale = new Vector3(0.8f, 0.1f, 1f);

            var hpBack = MakeSprite(root.transform, "HpBack", new Color(0.1f, 0.1f, 0.1f), 3);
            hpBack.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            hpBack.transform.localScale = new Vector3(0.8f, 0.12f, 1f);

            var hpFill = MakeSprite(root.transform, "HpFill", new Color(0.2f, 0.85f, 0.3f), 4);
            v.HpFill = hpFill.transform;
            return v;
        }

        private SpriteRenderer MakeSprite(Transform parent, string objName, Color color, int order)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _square;
            sr.color = color;
            sr.sortingOrder = order;
            sr.sharedMaterial = GetUnlitMaterial(); // 2D ışık gerekmesin diye ışıksız materyal
            return sr;
        }

        private Material GetUnlitMaterial()
        {
            if (_mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _mat = new Material(sh);
            }
            return _mat;
        }

        private static Sprite MakeSquareSprite()
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) return;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.82f, 0.84f, 0.88f);
            // Yatay genişlik (x: -4..4) hem yatay hem dikey ekrana sığsın
            _cam.orthographicSize = Mathf.Max(3f, 4.8f / _cam.aspect);
            _cam.transform.position = new Vector3(0f, 1f, -10f);
        }

        // GDD sınıf renkleri
        private static Color ClassColor(ClassType c)
        {
            switch (c)
            {
                case ClassType.Mage:     return new Color(0.60f, 0.30f, 0.85f); // mor
                case ClassType.Tank:     return new Color(1.00f, 0.55f, 0.10f); // turuncu
                case ClassType.Hunter:   return new Color(0.20f, 0.75f, 0.30f); // yeşil
                case ClassType.Assassin: return new Color(0.15f, 0.20f, 0.55f); // lacivert
                case ClassType.Support:  return new Color(1.00f, 0.50f, 0.70f); // pembe
                default:                 return new Color(0.85f, 0.15f, 0.15f); // kırmızı (Warrior)
            }
        }

        // ---- Basit test arayüzü ----

        private void OnGUI()
        {
            if (_sim == null) return;

            if (_nameStyle == null)
            {
                _nameStyle = new GUIStyle(GUI.skin.label);
                _nameStyle.normal.textColor = Color.black;
                _nameStyle.alignment = TextAnchor.MiddleCenter;
                _nameStyle.fontSize = 12;

                _infoStyle = new GUIStyle(GUI.skin.label);
                _infoStyle.normal.textColor = Color.black;
                _infoStyle.fontSize = 14;
            }

            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;

            // Karakter adı ve can
            if (_cam != null)
            {
                var units = _sim.State.Units;
                for (int i = 0; i < units.Count; i++)
                {
                    Unit u = units[i];
                    if (!u.IsAlive) continue;
                    Vector3 sp = _cam.WorldToScreenPoint(_views[i].Root.position + new Vector3(0f, 0.8f, 0f));
                    float gx = sp.x / s;
                    float gy = (Screen.height - sp.y) / s;
                    GUI.Label(new Rect(gx - 60f, gy - 10f, 120f, 20f),
                            TestRoster.Name(u.CharacterId) + " " + u.Hp +
                            (u.Shield > 0 ? " +" + u.Shield : ""), _nameStyle);
                }
            }

            GUILayout.BeginArea(new Rect(10f, 10f, w - 20f, 120f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1x", GUILayout.Width(50f))) speed = 1f;
            if (GUILayout.Button("2x", GUILayout.Width(50f))) speed = 2f;
            if (GUILayout.Button("Atla", GUILayout.Width(60f))) SkipToEnd();
            if (GUILayout.Button("Yeniden", GUILayout.Width(80f))) StartBattle();
            if (GUILayout.Button("Yeni seed", GUILayout.Width(90f))) { seed++; StartBattle(); }
            GUILayout.EndHorizontal();

            float sec = _sim.State.Tick / (float)SimConfig.TicksPerSecond;
            GUILayout.Label("Seed " + seed + " | Tick " + _sim.State.Tick + " (" + sec.ToString("0.0") +
                            " sn) | Hiz " + speed + "x | Sonuc: " + _sim.Outcome, _infoStyle);
            GUILayout.EndArea();
        }
    }
}