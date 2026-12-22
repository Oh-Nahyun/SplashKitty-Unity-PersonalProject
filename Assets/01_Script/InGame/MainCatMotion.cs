using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SplashKitty.InGame
{
    public sealed class MainCatMotion : MonoBehaviour
    {
        /// <summary>
        /// 허탕 뒤 앞발 털기가 끝날 때까지 앞발을 바라보는 시간
        /// </summary>
        private const float MissWatchDuration = .68f;

        private struct Aim
        {
            public Vector2 point;
            public FishActor fish;
            public int generation;
            public CatchKind kind;
            public float radius;

            public void Follow()
            {
                if (fish && fish.IsCatchable && fish.Generation == generation) point = fish.transform.position;
            }
        }

        private Camera _camera;
        private float _size;
        private Sprite _tubeOverride;
        private FishSpawner _school;
        private Aim _current;
        private Aim? _next;
        private Vector2 _start, _look = Vector2.down;
        private float _duration, _elapsed, _since = 10, _joy, _side = 1;
        private bool _moving, _missed;
        private SpriteRenderer _ring, _head, _portrait;
        private Material _gazeMaterial;
        private static readonly int Gaze = Shader.PropertyToID("_Gaze");
        private PawStrikeView _legs;
        private readonly SpriteRenderer[] _ripples = new SpriteRenderer[3];
        private Sprite _idle, _happy;
        private readonly SpriteRenderer[] _drops = new SpriteRenderer[4];
        private SpriteRenderer _contact;
        private int _skin;

        public event Action<Vector2, CatchKind, float> Struck;

        public Vector2 Position { get; private set; }
        public float Unit { get; private set; }
        public Rect Water { get; private set; }
        public bool IsDashing => _moving || _next.HasValue;
        public bool Started { get; private set; }

        public void Build(Camera camera, FishSpawner school, int skin, Color tint,
            float size = 1f, float travel = 40f, Sprite tube = null, Vector2? start = null)
        {
            _camera = camera;
            _size = size;
            _tubeOverride = tube;
            _school = school;
            Layout();
            Position = start ?? Water.center + Vector2.up * (40 * Unit - .06f*(Water.height + 140*Unit));
            transform.position = Position;
            _ring = PondArt.Layer(transform, "Tube", 4);
            _head = PondArt.Layer(transform, "Head", 6);
            _head.color = tint;
            _legs = gameObject.AddComponent<PawStrikeView>();
            _legs.Initialize(skin, 5, 9, travel);
            for (int i = 0; i < 3; i++)
            {
                var anchor = new GameObject("Surface").transform;
                anchor.SetParent(transform, false);
                anchor.localPosition = Vector2.up*51;
                anchor.localScale = new Vector3(1,.62f,1);
                _ripples[i] = PondArt.Layer(anchor, "Crest", -2);
            }
            _contact = PondArt.Layer(transform,"Contact",10);
            PondArt.Place(_contact, PondArt.Get("Ripple"),36,16);
            for (int i=0; i<4; i++)
            {
                _drops[i] = PondArt.Layer(transform,"Droplet",12);
                _drops[i].sprite = ProceduralSprites.Circle;
                _drops[i].color = new Color(.66f,.97f,1);
            }
            SetSkin(skin);
        }

        private void Layout()
        {
            float h = 2 * _camera.orthographicSize, w = h * _camera.aspect;
            Vector2 center = _camera.transform.position;
            Unit = Min(1.68f * h / _camera.pixelHeight, Min(w / 454, h / 492));
            float margin = Max(.113f * w, 57 * Unit);
            Water = Rect.MinMaxRect(center.x - w/2 + margin, center.y - h*.343f + 26*Unit,
                center.x + w/2 - margin, center.y + h*.398f - 140*Unit);
            Unit *= _size;
            transform.localScale = Vector3.one * Unit;
        }

        private void SetPortrait(int skin)
        {
            var catalog = Resources.Load<Core.ArtCatalog>(Core.ArtCatalog.ResourcePath);
            var portrait = catalog.Get(skin == 1 ? Core.ArtCatalog.Keys.CatCalico : Core.ArtCatalog.Keys.CatBlack);
            if (!_portrait) _portrait = PondArt.Layer(_head.transform, "Portrait", 6);
            _portrait.sprite = portrait;
            _portrait.color = _head.color;
            // Match the cropped portrait to the 627px tile in cat.png.
            const float tileScale = 800f / 627f;
            _portrait.transform.localScale = Vector3.one * ((skin == 1 ? 578f : 571f) * tileScale / portrait.bounds.size.x);
            _portrait.transform.localPosition = (skin == 1 ? new Vector2(-1, -5) : new Vector2(1, 1)) * tileScale;
            if (!_gazeMaterial) _gazeMaterial = new Material(Resources.Load<Shader>("KittyMotion/CalicoGaze"));
            _portrait.sharedMaterial = _gazeMaterial;
        }

        private void OnDestroy()
        {
            if (_gazeMaterial) Destroy(_gazeMaterial);
        }

        public void SetSkin(int skin)
        {
            SetPortrait(skin);
            if (_skin != skin) _legs.SetSkin(skin);
            _skin = skin;
            _idle = PondArt.Get("Head" + skin);
            _happy = PondArt.Get("Happy" + skin);
            PondArt.Place(_head, _idle, 122.4f, 122.4f);
            if (_tubeOverride)
            {
                _ring.sprite = _tubeOverride;
                _ring.transform.localScale = Vector3.one * (170f / _tubeOverride.bounds.size.x);
            }
            else PondArt.Place(_ring, PondArt.Get("Ring" + skin), 220, 140);
        }

        public void PlayCatch()
        {
            _joy = .56f;
            _missed = false;
        }

        public void RequestStrike(Vector2 point, CatchKind kind, float radius)
        {
            Started = true;
            FishActor fish = _school.FindNearestCatchable(point);
            float snap = Max(30 * 2 * _camera.orthographicSize / _camera.pixelHeight, 34 * Unit);
            if (fish && Vector2.Distance(point, fish.transform.position) > snap) fish = null;
            point.x = Clamp(point.x, Water.xMin - 12*Unit, Water.xMax + 12*Unit);
            point.y = Clamp(point.y, Water.yMin - 8*Unit, Water.yMax + 16*Unit);
            Aim aim = new() { point = point, fish = fish, generation = fish ? fish.Generation : 0,
                kind = kind, radius = radius };
            if (_moving || _since < .09f) _next = aim;
            else Begin(aim);
        }

        private void Begin(Aim aim)
        {
            _next = null;
            aim.Follow();
            _current = aim;
            _start = Position;
            float x = _camera.WorldToViewportPoint(aim.point).x;
            float dx = aim.point.x - Position.x;
            _side = x > .73f ? 1 : x < .27f ? -1 : Abs(dx) > 20*Unit ? Sign(dx) : -_side;
            float width = 2 * _camera.orthographicSize * _camera.aspect;
            _duration = Clamp(.095f + Vector2.Distance(Position, aim.point) / width * .19f, .13f, .245f);
            _elapsed = 0;
            _moving = true;
        }

        private void Update()
        {
            float dt = Min(.08f, Time.deltaTime);
            if (dt <= 0) return;
            Layout();
            _since += dt;
            _joy -= dt;
            // Match watchFish(): sample the aim before updating its tracked position.
            bool watchPaw = _moving || (_missed && _since < MissWatchDuration);
            FishActor near = watchPaw ? null : _school.FindNearestCatchable(Position);
            Vector2 focus = watchPaw ? _current.point : near ? (Vector2)near.transform.position : Position;
            Vector2 d = focus - Position - Vector2.up * (68 * Unit);
            _look = Vector2.Lerp(_look, d / Max(24*Unit, d.magnitude), 1 - Exp(-12*dt));
            if (!_moving && _next.HasValue && _since > .09f) Begin(_next.Value);
            if (!_moving) return;
            _current.Follow();
            _elapsed += dt;
            float p = Clamp01(_elapsed / _duration);
            Vector2 target = _current.point + new Vector2(-_legs.ContactX * _side, -_legs.ContactY) * Unit;
            float limit = _camera.orthographicSize * _camera.aspect - 98*Unit;
            target.x = _camera.transform.position.x + Clamp(target.x - _camera.transform.position.x,-limit,limit);
            Position = Vector2.Lerp(_start, target, p*p*(3-2*p));
            if (p < 1) return;
            _moving = false;
            _since = _joy = 0;
            _missed = true;
            Struck?.Invoke(_current.point, _current.kind, _current.radius);
        }

        private void LateUpdate()
        {
            float t = Time.time, phase = _moving ? Clamp01(_elapsed/_duration) : 0;
            float lift = Sin(phase*PI);
            float reach = _moving ? PawStrikeView.Extension(phase) : PawStrikeView.Recovery(_since);
            float lean = reach*_side;
            bool happy = !_moving && _joy > 0 && _since > .075f;
            float flick = !_moving && _missed && _since > .2f && _since < .68f
                ? Sin((_since-.2f)*41)*Sin((_since-.2f)*PI/.48f) : 0;
            transform.position = Position + Vector2.up * ((8*lift - 2*Sin(t*3))*Unit);
            _contact.enabled = reach > .65f;
            _contact.transform.localPosition = new Vector2(_side * _legs.ContactX, _legs.ContactY);
            for (int j=0; j<4; j++)
            {
                var drop = _drops[j];
                drop.enabled = flick != 0;
                if (!drop.enabled) continue;
                float a = Repeat((_since-.2f)*4+j*.25f,1);
                drop.transform.localPosition = new Vector2(_side*(36+a*30),24+22*Sin(a*PI)-j*4);
                drop.transform.localScale = new Vector3(4.4f,7,1)*(1-a);
            }
            _ring.transform.localPosition = Vector2.up * (_tubeOverride ? 60 : 52);
            _ring.transform.localRotation = PondArt.Rotation(.027f*Sin(t*2)+lean*.048f);
            _head.sprite = happy ? _happy : _idle;
            _head.enabled = happy;
            if (_portrait)
            {
                _portrait.enabled = !_head.enabled;
                if (_portrait.enabled) _gazeMaterial.SetVector(Gaze, new Vector4(_look.x, _look.y, _skin, 0));
            }
            _head.transform.localPosition = new Vector2(_look.x*4+lean*8,
                80-Sin(t*2.45f)*1.8f-reach*9+(happy?7:0));
            _head.transform.localRotation = PondArt.Rotation(.04f*Sin(t*1.44f)+_look.x*.094f+lean*.083f-(happy?.075f*_side:0));
            _legs.Pose(_side, reach, lift, flick);
            for (int i=0; i<3; i++)
            {
                float k = Repeat(t*.36f+i/3f,1);
                float size = (93+k*68)*2;
                var wave = _ripples[i];
                PondArt.Place(wave,PondArt.Get("Ripple"),size*1.133f,size*1.133f);
                wave.transform.localRotation = PondArt.Rotation(i*2+t*.13f);
                wave.color = new Color(1,1,1,(1-k)*.92f);
            }
        }

    }
}
