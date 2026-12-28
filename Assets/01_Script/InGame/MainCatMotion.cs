using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace SplashKitty.InGame
{
    public sealed class MainCatMotion : MonoBehaviour
    {
        /// <summary>
        /// 고양이와 물고기 크기의 기준 화면 높이와, 그 화면에서 튜브 좌표 1이 차지하는 픽셀. 화면이 커지거나 작아져도 같은 비율로 보임
        /// </summary>
        private const float ReferenceScreenHeight = 1080f, UnitPixels = 1.68f;

        /// <summary>
        /// 허탕 뒤 앞발 털기가 끝날 때까지 앞발을 바라보는 시간
        /// </summary>
        private const float MissWatchDuration = .68f;

        /// <summary>
        /// 고양이 묶음 정렬 순서 (물 표현 레이어와 연잎보다 위, 튀어 오른 물고기보다 아래)
        /// </summary>
        internal const int CatSortingOrder = 7;

        /// <summary>
        /// 화면 높이 1단위당 카메라에서 멀어지는 깊이 (위쪽 고양이가 뒤에 그려지도록)
        /// </summary>
        private const float DepthPerHeight = .01f;

        /// <summary>
        /// 고양이 위치에서 튜브 중심까지 높이 (튜브 좌표)
        /// </summary>
        private const float TubeLift = 56f;

        /// <summary>
        /// 다른 고양이와 겹치지 않게 잡는 튜브 타원 반지름 (튜브 좌표)
        /// </summary>
        private static readonly Vector2 TubeHalfSize = new(94f, 60f);

        /// <summary>
        /// 동료용 튜브 이미지 너비 (튜브 좌표, 기본 튜브 너비 220 기준)
        /// </summary>
        private const float OverrideTubeWidth = 170f;

        /// <summary>
        /// 튜브끼리 부딪혔을 때 흔들리는 시간 (초)
        /// </summary>
        private const float BumpDuration = .6f;

        /// <summary>
        /// 부딪힘 흔들림 왕복 횟수
        /// </summary>
        private const float BumpTurns = 2.5f;

        /// <summary>
        /// 부딪힘 때 튕겨 나가는 최대 거리 (튜브 좌표)
        /// </summary>
        private const float BumpShift = 7f;

        /// <summary>
        /// 부딪힘 때 튜브가 기우는 최대 각도 (rad)
        /// </summary>
        private const float BumpTilt = .14f;

        /// <summary>
        /// 앞발을 내리친 뒤 다음 타격까지 평소 대기 시간 (초)
        /// </summary>
        private const float StrikeCooldown = .09f;

        /// <summary>
        /// 허탕 친 뒤 앞발을 털기 시작하는 시각 (초)
        /// </summary>
        private const float FlickStart = .2f;

        /// <summary>
        /// 피버 중 클릭 한 번에 물장구를 이어 치는 시간 (초)
        /// </summary>
        private const float PaddleHold = .5f;

        /// <summary>
        /// 피버가 끝난 뒤 물에 빠졌다 떠오르는 연출의 재생 배속 (아래 Plunge 시각들은 1배속 기준)
        /// </summary>
        private const float PlungeSpeed = 2.3f;

        /// <summary>
        /// 피버가 끝난 뒤 튜브 구멍 속으로 미끄러져 내려가는 시간 (초)
        /// </summary>
        private const float PlungeSlide = .7f;

        /// <summary>
        /// 다 미끄러진 뒤 물속으로 쏙 빠져 잠기는 시각 (초)
        /// </summary>
        private const float PlungeSink = PlungeSlide + .22f;

        /// <summary>
        /// 물속에 잠겨 있다가 다시 떠오르기 시작하는 시각 (초)
        /// </summary>
        private const float PlungeSurface = PlungeSink + .83f;

        /// <summary>
        /// 다 떠올라 고개를 털기 시작하는 시각 (초)
        /// </summary>
        private const float PlungeRisen = PlungeSurface + .4f;

        /// <summary>
        /// 고개 털기를 마치고 평소 자세로 돌아오는 시각 (초)
        /// </summary>
        private const float PlungeEnd = PlungeRisen + .9f;

        /// <summary>
        /// 피버가 끝난 뒤 물에 빠졌다 나와 다시 찰박할 수 있을 때까지 실제로 걸리는 시간 (초)
        /// </summary>
        public const float PlungeDuration = PlungeEnd / PlungeSpeed;

        /// <summary>
        /// 빠지기 직전 튜브 구멍 속으로 미끄러져 내려간 깊이 (튜브 좌표)
        /// </summary>
        private const float SlideDepth = 30f;

        /// <summary>
        /// 미끄러질 때 앞발이 튜브 구멍 안쪽 가장자리를 붙잡으러 올라가는 높이 (튜브 좌표)
        /// </summary>
        private const float PawEdgeLift = 11f;

        /// <summary>
        /// 평소 앞발 정렬 순서 (튜브 앞 테두리보다 앞)
        /// </summary>
        private const int PawOrder = 9;

        /// <summary>
        /// 물에 빠지는 동안 앞발 정렬 순서 (튜브 앞 테두리 뒤로 숨김)
        /// </summary>
        private const int SunkPawOrder = 6;

        /// <summary>
        /// 물에 빠질 때 앞발이 튜브 구멍 가장자리에서 미끄러져 내려가는 거리 (튜브 좌표)
        /// </summary>
        private const float PawSlipDepth = 24f;

        /// <summary>
        /// 물에 쏙 빠질 때 추가로 가라앉는 깊이 (튜브 바닥 아래로 몸이 비치지 않는 한도)
        /// </summary>
        private const float SinkDepth = 9f;

        /// <summary>
        /// 다시 떠오를 때 앞발이 튜브 테두리 앞으로 나오는 몸 높이 (튜브 좌표)
        /// </summary>
        private const float PawEmergeHeight = -12f;

        /// <summary>
        /// 고개 털기 왕복 횟수
        /// </summary>
        private const float ShakeTurns = 3.5f;

        /// <summary>
        /// 튜브 앞쪽 테두리로 쓰는 튜브 그림 아래쪽 비율 (구멍 중심까지)
        /// </summary>
        private const float RimFrontFraction = 298f / 560f;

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
        private TubeWake _wake;
        private PawSplash _splash;
        private Sprite _idle, _happy;
        private readonly SpriteRenderer[] _drops = new SpriteRenderer[4];
        private SpriteRenderer _contact;
        private int _skin;
        private bool _fever;
        private float _paddle, _plunge = -1;

        /// <summary>
        /// 부딪힘 흔들림 경과 시간 (초, 흔들리지 않을 때 -1)
        /// </summary>
        private float _bumpElapsed = -1;

        /// <summary>
        /// 부딪힌 상대에게서 멀어지는 방향
        /// </summary>
        private Vector2 _bumpAway;

        /// <summary>
        /// 부딪힘 세기 (0~1)
        /// </summary>
        private float _bumpPower;

        /// <summary>
        /// 피버 중 앞발 타격 시간 배율
        /// </summary>
        private float _feverStrikeTimeScale = 1;

        /// <summary>
        /// 피버 중 다음 타격까지 대기 시간 (초)
        /// </summary>
        private float _feverStrikeCooldown = StrikeCooldown;
        private SpriteRenderer _rimFront;
        private Sprite _ringFull, _ringEmpty;

        public event Action<Vector2, CatchKind, float> Struck;

        /// <summary>
        /// 허탕 치고 앞발을 털기 시작할 때 알리는 이벤트
        /// </summary>
        public event Action Flicked;

        public event Action<Vector2> Plunged;
        public event Action<Vector2> Surfaced;

        /// <summary>
        /// 물 밖으로 나와 고개를 털기 시작할 때 알리는 이벤트
        /// </summary>
        public event Action<Vector2> Shaken;

        public Vector2 Position { get; private set; }
        public float Unit { get; private set; }
        public Rect Water { get; private set; }
        private bool IsPaddling => _fever && (_paddle > 0 || _moving);
        public bool IsDashing => _moving || _next.HasValue;
        public bool Started { get; private set; }

        /// <summary>
        /// 타이틀 배경용인지 여부. 배경에서는 첫 찰박을 기다리지 않고 물고기가 헤엄쳐 다니며, 시간이 지나도 사라지지 않음
        /// </summary>
        public bool IsBackdrop { get; set; }

        public bool IsPlunging => _plunge >= 0;
        public Vector2 TubeCenter => Position + Vector2.up * (TubeLift * Unit);
        private Vector2 SurfaceCenter => Position + Vector2.up * (TubeRipple.Lift * Unit);
        public Vector2 TubeRadii => TubeHalfSize * Unit;
        public Vector2? AimPoint => _moving ? _current.point : _next.HasValue ? _next.Value.point : null;

        public void Bump(Vector2 away, float power)
        {
            if (away.sqrMagnitude < 1e-6f) return;

            _bumpElapsed = 0;
            _bumpAway = away.normalized;
            _bumpPower = Clamp01(power);
        }

        // 처음엔 상대 반대쪽으로 튕겼다가 점점 잦아들며 출렁임
        private float BumpWave => _bumpElapsed < 0 ? 0
            : Sin(_bumpElapsed / BumpDuration * BumpTurns * 2 * PI) * Pow(1 - _bumpElapsed / BumpDuration, 2) * _bumpPower;

        public void Nudge(Vector2 delta, Rect bounds)
        {
            Vector2 moved = Position + delta;
            moved.x = Clamp(moved.x, bounds.xMin, bounds.xMax);
            moved.y = Clamp(moved.y, bounds.yMin, bounds.yMax);
            if (_moving) _start += moved - Position;
            Position = moved;
        }

        /// <summary>
        /// 지정한 자리로 바로 옮김
        /// </summary>
        public void Place(Vector2 position) => Position = position;

        // 같은 정렬 순서의 고양이와 갈대끼리는 카메라 거리로 겹침이 정해지므로, 화면 아래쪽일수록 가깝게 둠
        internal static Vector3 DepthSorted(Vector2 position) => DepthSorted(position, position.y);

        internal static Vector3 DepthSorted(Vector2 position, float footY) => new(position.x, position.y, footY * DepthPerHeight);

        public void Build(Camera camera, FishSpawner school, int skin, Color tint,
            float size = 1f, float travel = 40f, Sprite tube = null, Vector2? start = null)
        {
            _camera = camera;
            _size = size;
            _tubeOverride = tube;
            _school = school;
            Layout();
            Position = start ?? Water.center + Vector2.up * (40 * Unit - .06f*(Water.height + 140*Unit));
            transform.position = DepthSorted(Position);
            if (!TryGetComponent(out SortingGroup group)) group = gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = CatSortingOrder;
            _ring = PondArt.Layer(transform, "Tube", 4);
            _head = PondArt.Layer(transform, "Head", 6);
            _head.color = tint;
            _legs = gameObject.AddComponent<PawStrikeView>();
            _legs.Initialize(skin, 5, PawOrder, travel);
            TubeRipple.Attach(transform, _tubeOverride);
            _wake = gameObject.AddComponent<TubeWake>();
            _splash = gameObject.AddComponent<PawSplash>();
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
            Unit = Min(UnitPixels * h / ReferenceScreenHeight, w / 454);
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
                _ring.transform.localScale = Vector3.one * (OverrideTubeWidth / _tubeOverride.bounds.size.x);
            }
            else PondArt.Place(_ring, PondArt.Get("Ring" + skin), 220, 140);
            _ringFull = _ring.sprite;
            _ringEmpty = _tubeOverride ? _ringFull : PondArt.Get("Ring" + skin + "Empty");
            if (!_rimFront) _rimFront = PondArt.Layer(transform, "TubeFront", 7);
            PondArt.Place(_rimFront, PondArt.GetLower("Ring" + skin + "Empty", RimFrontFraction), 220, 140 * RimFrontFraction);
        }

        /// <summary>
        /// 앞발로 찰박한 자리에 물보라를 냄
        /// </summary>
        internal void PlaySplash(Vector2 point, float radius, PawSplashStyle style) => _splash.Play(point, radius, style);

        public void PlayCatch()
        {
            _joy = .56f;
            _missed = false;
        }

        public void BeginFever(float strikeTimeScale, float strikeCooldown)
        {
            _fever = true;
            _feverStrikeTimeScale = strikeTimeScale;
            _feverStrikeCooldown = strikeCooldown;
        }

        private float Cooldown => _fever ? _feverStrikeCooldown : StrikeCooldown;

        public void EndFever()
        {
            _fever = false;
            _paddle = 0;
            _plunge = 0;
            _next = null;
            _missed = false;
        }

        public void RequestStrike(Vector2 point, CatchKind kind, float radius)
        {
            if (IsPlunging) return;
            if (_fever && kind == CatchKind.Paw) _paddle = PaddleHold;
            Started = true;
            FishActor fish = _school.FindNearestCatchable(point);
            float snap = Max(30 * 2 * _camera.orthographicSize / _camera.pixelHeight, 34 * Unit);
            if (fish && Vector2.Distance(point, fish.transform.position) > snap) fish = null;
            point.x = Clamp(point.x, Water.xMin - 12*Unit, Water.xMax + 12*Unit);
            point.y = Clamp(point.y, Water.yMin - 8*Unit, Water.yMax + 16*Unit);
            Aim aim = new() { point = point, fish = fish, generation = fish ? fish.Generation : 0,
                kind = kind, radius = radius };
            if (_moving || _since < Cooldown) _next = aim;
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
            _duration = Clamp(.095f + Vector2.Distance(Position, aim.point) / width * .19f, .13f, .245f)
                * (_fever ? _feverStrikeTimeScale : 1);
            _elapsed = 0;
            _moving = true;
            _wake.Begin(SurfaceCenter, _duration);
        }

        private void Update()
        {
            float dt = Min(.08f, Time.deltaTime);
            if (dt <= 0) return;
            Layout();
            float sinceBefore = _since;
            _since += dt;
            if (sinceBefore <= FlickStart && _since > FlickStart && _missed && !_moving && !IsPaddling && !IsPlunging) Flicked?.Invoke();
            _joy -= dt;
            _paddle -= dt;
            TickPlunge(dt);
            if (_bumpElapsed >= 0 && (_bumpElapsed += dt) >= BumpDuration) _bumpElapsed = -1;
            // Match watchFish(): sample the aim before updating its tracked position.
            bool watchPaw = _moving || (_missed && _since < MissWatchDuration);
            FishActor near = watchPaw ? null : _school.FindNearestCatchable(Position);
            Vector2 focus = watchPaw ? _current.point : near ? (Vector2)near.transform.position : Position;
            Vector2 d = focus - Position - Vector2.up * (68 * Unit);
            _look = Vector2.Lerp(_look, d / Max(24*Unit, d.magnitude), 1 - Exp(-12*dt));
            if (!_moving && _next.HasValue && _since > Cooldown && !IsPlunging) Begin(_next.Value);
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

        private void TickPlunge(float dt)
        {
            if (!IsPlunging) return;

            float before = _plunge;
            _plunge += dt * PlungeSpeed;
            if (before < PlungeSink && _plunge >= PlungeSink) Plunged?.Invoke(Position);
            if (before < PlungeSurface && _plunge >= PlungeSurface) Surfaced?.Invoke(Position);
            if (before < PlungeRisen && _plunge >= PlungeRisen) Shaken?.Invoke(Position);
            if (_plunge >= PlungeEnd) _plunge = -1;
        }

        private float SlideAmount => !IsPlunging ? 0 : SmoothStep(0, 1, _plunge / PlungeSlide);

        private float SinkAmount => !IsPlunging ? 0 : Clamp01((_plunge - PlungeSlide) / (PlungeSink - PlungeSlide));

        private bool BodyVisible => !IsPlunging || _plunge < PlungeSink || _plunge >= PlungeSurface;

        private bool IsShaking => IsPlunging && _plunge >= PlungeRisen;

        private float ShakeFade => IsShaking ? 1 - (_plunge - PlungeRisen) / (PlungeEnd - PlungeRisen) : 0;

        private float ShakeSwing => IsShaking ? Sin((_plunge - PlungeRisen) / (PlungeEnd - PlungeRisen) * ShakeTurns * 2 * PI) * ShakeFade : 0;

        private float RimFrontAlpha => !IsPlunging ? 0 : _plunge < PlungeSink ? Clamp01(SlideAmount * 5)
            : _plunge < PlungeSurface ? 0 : IsShaking ? ShakeFade : 1;

        private Vector2 BodyOffset(float t, out float tilt)
        {
            float slide = SlideAmount;
            Vector2 offset = Vector2.down * (SlideDepth * slide);

            tilt = .05f * slide * Sin(t * 7);
            if (_plunge < PlungeSink)
            {
                float k = SinkAmount;
                return offset + Vector2.down * (SinkDepth * k * k);
            }

            tilt = .42f * ShakeSwing;
            float rise = Clamp01((_plunge - PlungeSurface) / (PlungeRisen - PlungeSurface)) - 1;
            return new Vector2(12 * ShakeSwing, 40 * (2.70158f * rise * rise * rise + 1.70158f * rise * rise));
        }

        private void LateUpdate()
        {
            _wake.Tick(SurfaceCenter, _tubeOverride ? Unit * TubeRipple.SmallTubeScale : Unit, _moving, Min(.08f, Time.deltaTime));
            float t = Time.time, phase = _moving ? Clamp01(_elapsed/_duration) : 0;
            float lift = Sin(phase*PI);
            float reach = _moving ? PawStrikeView.Extension(phase) : PawStrikeView.Recovery(_since);
            bool paddling = IsPaddling;
            float lean = paddling ? 0 : reach*_side;
            bool happy = paddling || IsShaking || (!_moving && _joy > 0 && _since > .075f);
            bool visible = BodyVisible;
            Vector2 body = BodyOffset(t, out float tilt);
            float flick = !_moving && _missed && _since > FlickStart && _since < .68f
                ? Sin((_since-.2f)*41)*Sin((_since-.2f)*PI/.48f) : 0;
            float bump = BumpWave;
            tilt -= _bumpAway.x * bump * BumpTilt;
            transform.position = DepthSorted(Position) + Vector3.up * ((8*lift - 2*Sin(t*3))*Unit)
                + (Vector3)(_bumpAway * (bump * BumpShift * Unit));
            _splash.Tick(Min(.08f, Time.deltaTime));
            _contact.enabled = visible && (paddling || reach > .65f);
            float paddleSide = _legs.PaddleDepth(0) > _legs.PaddleDepth(1) ? -1 : 1;
            _contact.transform.localPosition = paddling
                ? new Vector2(paddleSide * 40, 6) + body
                : new Vector2(_side * _legs.ContactX, _legs.ContactY);
            for (int j=0; j<4; j++)
            {
                var drop = _drops[j];
                if (IsShaking)
                {
                    float arc = Repeat((_plunge-PlungeRisen)*2.6f+j*.25f,1);
                    float dir = j % 2 == 0 ? -1 : 1;
                    drop.enabled = ShakeFade > .15f;
                    drop.transform.localPosition = new Vector2(dir*(46+arc*44),92+26*Sin(arc*PI)-j*5) + body;
                    drop.transform.localScale = new Vector3(4.4f,7,1)*(1-arc);
                    continue;
                }
                if (paddling && visible)
                {
                    drop.enabled = true;
                    float arc = Repeat(t*3.4f+j*.25f,1);
                    float dir = j % 2 == 0 ? -1 : 1;
                    drop.transform.localPosition = new Vector2(dir*(38+arc*30),8+30*Sin(arc*PI)-j*3) + body;
                    drop.transform.localScale = new Vector3(4.4f,7,1)*(1-arc);
                    continue;
                }
                drop.enabled = flick != 0;
                if (!drop.enabled) continue;
                float a = Repeat((_since-.2f)*4+j*.25f,1);
                drop.transform.localPosition = new Vector2(_side*(36+a*30),24+22*Sin(a*PI)-j*4);
                drop.transform.localScale = new Vector3(4.4f,7,1)*(1-a);
            }
            _ring.transform.localPosition = Vector2.up * (_tubeOverride ? 60 : 52);
            float splashWobble = IsPlunging ? .14f * Sin(t * 11) * Clamp01(1 - _plunge / PlungeEnd) : 0;
            _ring.transform.localRotation = PondArt.Rotation(.027f*Sin(t*2)+lean*.048f-tilt*.35f+splashWobble-_bumpAway.x*bump*BumpTilt);
            _ring.sprite = visible ? _ringFull : _ringEmpty;
            float rimAlpha = RimFrontAlpha;
            _rimFront.enabled = rimAlpha > 0 && !_tubeOverride;
            _rimFront.color = new Color(1, 1, 1, rimAlpha);
            _rimFront.transform.localPosition = _ring.transform.localPosition;
            _rimFront.transform.localRotation = _ring.transform.localRotation;
            _head.sprite = happy ? _happy : _idle;
            _head.enabled = visible && happy;
            if (_portrait)
            {
                _portrait.enabled = visible && !happy;
                if (_portrait.enabled) _gazeMaterial.SetVector(Gaze, new Vector4(_look.x, _look.y, _skin, 0));
            }
            _head.transform.localPosition = new Vector2(_look.x*4+lean*8,
                80-Sin(t*2.45f)*1.8f-(paddling?0:reach*9)+(happy?7:0)) + body;
            _head.transform.localRotation = PondArt.Rotation(.04f*Sin(t*1.44f)+_look.x*.094f+lean*.083f-(happy&&!paddling?.075f*_side:0)+tilt);
            bool sinking = IsPlunging && _plunge < PlungeSink;
            // 팔은 튜브 바닥 아래로 삐져나오지 않도록 미끄러진 깊이에서 멈춤
            _legs.Offset = sinking ? new Vector2(body.x, Max(body.y, -SlideDepth)) : body;
            bool sunk = IsPlunging && _plunge >= PlungeSlide && (_plunge < PlungeSurface || body.y < PawEmergeHeight);
            _legs.PawOffset = sinking
                ? new Vector2(body.x, PawEdgeLift * SlideAmount - PawSlipDepth * SinkAmount)
                : body;
            _legs.SetPawOrder(sunk ? SunkPawOrder : PawOrder);
            _legs.SetVisible(visible);
            if (paddling) _legs.PosePaddle();
            else _legs.Pose(_side, reach, lift, flick);
        }

    }
}
