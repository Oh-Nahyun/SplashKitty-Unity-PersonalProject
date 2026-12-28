using System.Collections.Generic;
using SplashKitty.Data;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 물고기 종의 무리 성향
    /// </summary>
    public enum FishSocial
    {
        /// <summary>
        /// 혼자 다님
        /// </summary>
        Solitary,

        /// <summary>
        /// 느슨하게 모여 다님
        /// </summary>
        Loose,

        /// <summary>
        /// 무리를 지어 다님
        /// </summary>
        School,
    }

    /// <summary>
    /// 물고기 종의 헤엄 방식
    /// </summary>
    public enum FishMotion
    {
        /// <summary>
        /// 고르게 헤엄침
        /// </summary>
        Steady,

        /// <summary>
        /// 짧게 튀어 나갔다가 미끄러지듯 멈추기를 반복
        /// </summary>
        Darting,

        /// <summary>
        /// 꼬리를 크게 저으며 한 번 저을 때마다 출렁이듯 나아감
        /// </summary>
        Flowing,

        /// <summary>
        /// 거의 제자리에 머물다가 가끔 빠르게 덮침
        /// </summary>
        Lurking,

        /// <summary>
        /// 몸 전체를 구불구불 흔들며 나아감
        /// </summary>
        Serpentine,

        /// <summary>
        /// 꼬리를 거의 쓰지 않고 크게 돌며 미끄러지듯 나아감
        /// </summary>
        Gliding,

        /// <summary>
        /// 방향을 잘 바꾸지 않고 묵직하게 곧게 나아감
        /// </summary>
        Cruising,
    }

    public class FishActor : MonoBehaviour
    {
        private const string GoldenKey = "fish_golden";

        /// <summary>
        /// 황금 물고기 기본 크기 배율, 크기 등급 배율에 곱함
        /// </summary>
        private const float GoldenScale = 1.13f;

        /// <summary>
        /// 크기 배율 1일 때 몸길이의 절반 (MainCatMotion.Unit 배수)
        /// </summary>
        private const float HalfLength = 30f;

        /// <summary>
        /// 무리 중심이 앞이나 뒤에 있을 때 속도를 맞추는 정도
        /// </summary>
        private const float FlockSpeedMatch = .3f;

        /// <summary>
        /// 튀어 나가기 한 번 주기 (초)
        /// </summary>
        private const float DartPeriod = 1.5f;

        /// <summary>
        /// 덮치기 한 번 주기 (초)
        /// </summary>
        private const float LurkPeriod = 4f;

        /// <summary>
        /// 몸 전체를 휘게 그리는 셰이더 리소스 경로 (구불구불 헤엄치는 종)
        /// </summary>
        private const string BendShaderPath = "Pond/Bend";

        /// <summary>
        /// 꼬리 끝 물결 높이, 그림 픽셀 (Gait.TailAmp 배수)
        /// </summary>
        private const float BendWavePixels = 44f;

        /// <summary>
        /// 방향을 틀 때 꼬리 끝이 휘는 최대 높이, 그림 픽셀 (그림 위아래 여백보다 작아야 함)
        /// </summary>
        private const float BendTurnPixels = 12f;

        private static readonly int BendPhaseId = Shader.PropertyToID("_Phase");
        private static readonly int BendWaveId = Shader.PropertyToID("_Wave");
        private static readonly int BendTurnId = Shader.PropertyToID("_Turn");
        private static Material _bendMaterial;

        // Per-style tail and body swing, wander, turn limit, and how strongly tail beat follows effort.
        private readonly struct Gait
        {
            public readonly float TailAmp, BodyAmp, Wander, TurnLimit, BeatEffort;

            public Gait(float tailAmp, float bodyAmp, float wander, float turnLimit, float beatEffort)
            {
                TailAmp = tailAmp;
                BodyAmp = bodyAmp;
                Wander = wander;
                TurnLimit = turnLimit;
                BeatEffort = beatEffort;
            }
        }

        private static readonly Dictionary<FishMotion, Gait> Gaits = new()
        {
            { FishMotion.Steady, new Gait(.26f, .055f, 1f, 3.3f, 0f) },
            { FishMotion.Darting, new Gait(.3f, .06f, 1.1f, 4f, .7f) },
            { FishMotion.Flowing, new Gait(.38f, .08f, .9f, 2.6f, 0f) },
            { FishMotion.Lurking, new Gait(.2f, .04f, .6f, 4.5f, .75f) },
            { FishMotion.Serpentine, new Gait(.5f, .03f, 1f, 2.8f, 0f) },
            { FishMotion.Gliding, new Gait(.1f, .02f, .5f, 1.8f, 0f) },
            { FishMotion.Cruising, new Gait(.2f, .04f, .4f, 2f, 0f) },
        };

        // Crop: (width, height, tail joint x, body center y), measured from the upper left of the art.
        // Speed scales swim pace per species; each region stays near 1.0 when weighted by rarity spawn rates.
        // Social sets how a species groups: spawn group size and same-species flocking.
        // Motion sets the swim style; every style averages 1x pace so catch rates stay balanced.
        private readonly struct Look
        {
            public readonly string Texture;
            public readonly Vector4 Crop;
            public readonly float Beat;
            public readonly float Speed;
            public readonly FishSocial Social;
            public readonly FishMotion Motion;

            public Look(string texture, Vector4 crop, float beat, float speed = 1f, FishSocial social = FishSocial.Loose,
                FishMotion motion = FishMotion.Steady)
            {
                Motion = motion;
                Texture = texture;
                Crop = crop;
                Beat = beat;
                Speed = speed;
                Social = social;
            }
        }

        private static readonly Dictionary<string, Look> Looks = new()
        {
            { "fish_ryukin", new Look("Fish0", new(396,214,186,103), 5.3f, 0.8f, motion: FishMotion.Flowing) },
            { "fish_kohaku", new Look("Fish1", new(441,206,137,106), 4.6f) },
            { "fish_pink", new Look("Fish2", new(383,145,112,71), 7.1f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_blue", new Look("Fish3", new(425,149,147,71), 6.2f) },
            { "fish_sanke", new Look("Fish4", new(411,193,136,87), 4.4f) },
            { GoldenKey, new Look("Fish5", new(448,194,187,92), 4.1f, 0.95f, motion: FishMotion.Flowing) },
            { "fish_medaka", Species("fish_medaka", new(403,134,120,67), 7.6f, 1.1f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_crucian", Species("fish_crucian", new(445,232,132,116), 5f, 0.85f) },
            { "fish_catfish", Species("fish_catfish", new(465,210,132,105), 3.8f, 0.8f, social: FishSocial.Solitary, motion: FishMotion.Lurking) },
            { "fish_pale_chub", Species("fish_pale_chub", new(445,174,134,87), 6.8f, 1.1f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_minnow", Species("fish_minnow", new(424,138,129,69), 7.2f, 0.9f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_rainbow_trout", Species("fish_rainbow_trout", new(457,186,136,93), 5.6f) },
            { "fish_masu", Species("fish_masu", new(456,184,135,92), 5.4f) },
            { "fish_ayu", Species("fish_ayu", new(445,158,134,79), 6.4f, 1.15f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_spring_koi", Species("fish_spring_koi", new(488,300,185,150), 3.9f, 0.8f, social: FishSocial.Solitary, motion: FishMotion.Flowing) },
            { "fish_smelt", Species("fish_smelt", new(425,110,134,55), 7.4f, 1.1f, social: FishSocial.School, motion: FishMotion.Darting) },
            { "fish_mandarin", Species("fish_mandarin", new(456,208,131,104), 4.8f, 0.85f, social: FishSocial.Solitary, motion: FishMotion.Lurking) },
            { "fish_eel", Species("fish_eel", new(514,138,249,69), 3.4f, 0.8f, social: FishSocial.Solitary, motion: FishMotion.Serpentine) },
            { "fish_sturgeon", Species("fish_sturgeon", new(489,184,157,92), 3.6f, 0.8f, social: FishSocial.Solitary, motion: FishMotion.Cruising) },
            { "fish_ghost_ray", Species("fish_ghost_ray", new(430,308,167,154), 3f, 0.85f, social: FishSocial.Solitary, motion: FishMotion.Gliding) },
            { "fish_arowana", Species("fish_arowana", new(515,222,159,111), 3.7f, 0.9f, social: FishSocial.Solitary, motion: FishMotion.Cruising) },
        };

        private static readonly Dictionary<string, Sprite[]> Parts = new();

        private static Look Species(string key, Vector4 crop, float beat, float speed = 1f, FishSocial social = FishSocial.Loose,
            FishMotion motion = FishMotion.Steady) => new("Species/" + key, crop, beat, speed, social, motion);

        /// <summary>
        /// 종의 무리 성향
        /// </summary>
        public static FishSocial GetSocial(string spriteKey) =>
            Looks.TryGetValue(spriteKey, out Look look) ? look.Social : FishSocial.Loose;
        private enum State { Swimming, Flying, Leaving }
        private State _state;
        private MainCatMotion _cat;
        private FishGlint _glint;
        private SpriteRenderer _body, _tail, _shade, _shadeTail, _wake, _glow;
        private string _key;
        private Look _look;
        private Gait _gait;
        private float _effort = 1;
        private int _cycle;
        private bool _bend;
        private Material _spriteMaterial;
        private MaterialPropertyBlock _bendBlock;
        private float _life;
        private float _phase, _seed, _pace, _heading, _tailHeading, _age, _lifetime, _timer, _sign, _height;
        private Vector2 _anchor, _from;
        private Transform _catcher;
        private Color _halo;
        public FishRow Fish { get; private set; }
        public Color Tint { get; set; } = Color.white;

        /// <summary>
        /// 가까운 물고기에게서 멀어지는 방향, FishSpawner가 매 프레임 계산 (월드 좌표)
        /// </summary>
        public Vector2 Separation { get; set; }

        /// <summary>
        /// 같은 종 무리 쪽으로 향하려는 방향 (모이기 + 방향 맞추기), FishSpawner가 매 프레임 계산 (월드 좌표)
        /// </summary>
        public Vector2 Flock { get; set; }

        /// <summary>
        /// 같은 종 무리 중심 쪽 방향, 속도 맞추기에 사용 (월드 좌표, 길이 0~1)
        /// </summary>
        public Vector2 FlockPull { get; set; }

        /// <summary>
        /// 이 물고기 종의 무리 성향
        /// </summary>
        public FishSocial Social => _look.Social;

        /// <summary>
        /// 함께 등장한 무리 번호, 같은 번호끼리만 무리 지어 다님
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// 이 물고기의 그림 키
        /// </summary>
        public string Key => _key;

        /// <summary>
        /// 헤엄치는 방향 (월드 좌표 단위 벡터)
        /// </summary>
        public Vector2 Direction => new(Cos(_heading),-Sin(_heading));
        public int SizeIndex { get; private set; }

        /// <summary>
        /// 화면에 그리는 크기 배율, 크기 등급과 개체 차이를 함께 반영
        /// </summary>
        public float Scale { get; private set; } = 1;

        /// <summary>
        /// 큰 물고기가 몸집만큼 더 쉽게 맞도록 잡기 반경에 더하는 거리 (월드 좌표), 배율 1 이하는 0
        /// </summary>
        public float CatchReach => Max(0,Scale-1)*HalfLength*_cat.Unit;
        public bool IsCatchable => _state == State.Swimming;
        public int Generation { get; private set; }

        public void Build()
        {
            _body = PondArt.Layer(transform,"Body",2);
            _spriteMaterial = _body.sharedMaterial;
            _tail = PondArt.Layer(transform,"Tail",1);
            _shade = PondArt.Layer(transform,"Shadow",-3);
            _shadeTail = PondArt.Layer(transform,"TailShadow",-4);
            _wake = PondArt.Layer(transform,"Wake",2);
            _glow = PondArt.Layer(transform,"Glow",0);
            _glint = new FishGlint(transform);
            _glow.sprite = ProceduralSprites.SoftCircle;
            _glow.transform.localScale = new Vector3(80,50,1);
        }

        private void SetParts()
        {
            Vector4 crop = _look.Crop;
            Texture2D tex = PondArt.Get(_look.Texture).texture;
            if (!Parts.TryGetValue(_key, out Sprite[] parts)) Parts[_key] = parts = new Sprite[2];
            float joint = crop.z/crop.x;
            float overlap = .012f;
            // Bending fish draw as one whole picture on the body layer so they curve instead of folding at the joint.
            _tail.enabled = _shadeTail.enabled = !_bend;
            Material material = _bend ? _bendMaterial : _spriteMaterial;
            _body.sharedMaterial = _shade.sharedMaterial = material;
            if (!_bend)
            {
                _body.SetPropertyBlock(null);
                _shade.SetPropertyBlock(null);
            }
            for (int i = _bend ? 1 : 0; i<2; i++)
            {
                // Snap to whole pixels so the body slice never overshoots the texture edge.
                float x = i == 0 || _bend ? 0 : Round((joint-overlap)*tex.width);
                float w = i == 0 ? Round((joint+overlap)*tex.width) : tex.width-x;
                float left = x/tex.width;
                float width = w/tex.width;
                if (!parts[i])
                {
                    var rect = new Rect(x,0,w,tex.height);
                    var pivot = new Vector2((joint-left)/width,1-crop.w/crop.y);
                    parts[i] = Sprite.Create(tex,rect,pivot,1,0,SpriteMeshType.FullRect);
                }
                var part = i == 0 ? _tail : _body;
                var shade = i == 0 ? _shadeTail : _shade;
                PondArt.Place(part,parts[i],60*width,60*crop.y/crop.x);
                shade.sprite = part.sprite;
                shade.transform.localScale = part.transform.localScale;
                part.transform.localPosition = Vector2.right * (60*(joint-.57f));
            }
        }

        public void Spawn(FishRow fish, int sizeIndex, float sizeScale, int rarityRank, Color? glow, Vector2 position, float lifetime,
            MainCatMotion cat, float randomA, float randomB)
        {
            Generation++;
            Fish = fish;
            SizeIndex = sizeIndex;
            _cat = cat;
            _key = Looks.ContainsKey(fish.spriteKey) ? fish.spriteKey : "fish_pink";
            _look = Looks[_key];
            Scale = sizeScale*(_key == GoldenKey ? GoldenScale : 1);
            _glint.Setup(rarityRank,randomA,60*_look.Crop.y/_look.Crop.x);
            _gait = Gaits[_look.Motion];
            _bend = _look.Motion == FishMotion.Serpentine && BendMaterial() != null;
            _effort = 1;
            _cycle = int.MinValue;
            _state = State.Swimming;
            _anchor = Rect.PointToNormalized(cat.Water,position);
            // Stagger expiry so the opening school does not disappear on one frame.
            _life = cat.Started ? 0 : -randomB * lifetime;
            _lifetime = lifetime;
            _age = cat.Started ? 0 : 2;
            _seed = randomA*PI*2;
            _phase = Random.value*PI*2;
            _pace = (18+19*randomB)*_look.Speed;
            Vector2 to = cat.Position + Vector2.up*(58*cat.Unit) - position;
            _heading = _tailHeading = Atan2(-to.y,to.x)+(Random.value-.5f)*1.9f;
            _halo = glow ?? Color.clear;
            _glow.enabled = glow.HasValue;
            _body.sortingOrder = 2;
            _tail.sortingOrder = 1;
            _shade.enabled = _shadeTail.enabled = true;
            SetParts();
            transform.position = position;
            Tick(0);
        }

        private static float Wrap(float a) => Atan2(Sin(a),Cos(a));

        public bool Tick(float dt)
        {
            dt = Min(dt,.08f);
            _timer += dt;
            float u = _cat.Unit;
            if (_state == State.Flying)
            {
                float k = Clamp01(_timer/.56f);
                Vector2 end = _catcher ? (Vector2)_catcher.position : _from;
                Vector2 pos = Vector2.Lerp(_from,end+Vector2.up*(27*u),k);
                pos += new Vector2(Sin(k*PI)*42*_sign,4*k*(1-k)*_height)*u;
                transform.SetPositionAndRotation(pos,PondArt.Rotation(_heading+_sign*k*4.8f));
                transform.localScale = Vector3.one*(u*Scale*(1-k*k));
                _tail.transform.localRotation = PondArt.Rotation(.26f*Sin(_phase+k*9));
                if (_bend) ApplyBend(_phase+k*9,0);
                return k < 1;
            }

            bool idle = !_cat.Started && !_cat.IsBackdrop;
            _age += dt;
            if (_cat.Started) _life += dt;
            if (_life >= _lifetime) BeginLeave();
            float beat = Time.time*.78f+_seed;
            _effort = idle ? 1 : Effort(beat);
            Swim(dt,beat,idle,u);
            _tailHeading += Wrap(_heading-_tailHeading)*(1-Exp(-7*dt));
            float stroke = Lerp(1,Clamp(_effort,.25f,2f),_gait.BeatEffort);
            _phase += dt*_look.Beat*(idle?.76f:1)*(1+.14f*Sin(beat))*stroke;
            float alpha = _state == State.Leaving ? Clamp01(1-_timer/.4f) : 1;
            float size = Scale*Min(1,_age*3+.28f);
            transform.localScale = Vector3.one*(u*size);
            transform.rotation = PondArt.Rotation(_heading+_gait.BodyAmp*Sin(_phase-.85f));
            float sweep = _gait.TailAmp*Sin(_phase)+Clamp(Wrap(_tailHeading-_heading),-.32f,.32f);
            _tail.transform.localRotation = _shadeTail.transform.localRotation = PondArt.Rotation(sweep);
            if (_bend) ApplyBend(_phase,Clamp(Wrap(_tailHeading-_heading),-.32f,.32f));
            _body.color = _tail.color = new Color(Tint.r,Tint.g,Tint.b,alpha);
            _glow.color = _halo*new Color(1,1,1,alpha);
            float depth = 1+.16f*Sin(Time.time*1.1f+_seed);
            Vector3 shadow = new Vector3(-6,-9,0)*(depth*u*size);
            _shade.transform.position = _shadeTail.transform.position = _body.transform.position+shadow;
            _shade.color = _shadeTail.color = new Color(.024f,.306f,.376f,.24f/depth*alpha);
            float wave = Repeat(Time.time*.39f+_seed,1);
            _wake.enabled = wave < .67f;
            if (_wake.enabled)
            {
                float width = 80*(14+12*wave)/18;
                PondArt.Place(_wake,PondArt.Get("Wake"),width,width);
                _wake.transform.localPosition = Vector2.right*13;
                _wake.color = new Color(1,1,1,.56f*Sin(wave/.67f*PI)*alpha);
            }
            _glint.Tick(size,alpha);
            return alpha > 0;
        }

        private static Material BendMaterial()
        {
            if (_bendMaterial == null)
            {
                Shader shader = Resources.Load<Shader>(BendShaderPath);
                if (shader != null) _bendMaterial = new Material(shader);
            }
            return _bendMaterial;
        }

        /// <summary>
        /// 몸 전체가 휘는 물결과 방향 전환 굽힘을 셰이더에 넘김
        /// </summary>
        private void ApplyBend(float phase, float turn)
        {
            _bendBlock ??= new MaterialPropertyBlock();
            float height = _look.Crop.y;
            // Matches the old hinged tail: the tail tip moves joint length * sin(turn), eased and capped by the art padding.
            float bendPixels = Clamp(Sin(turn)*_look.Crop.z*.8f,-BendTurnPixels,BendTurnPixels);
            _body.GetPropertyBlock(_bendBlock);
            _bendBlock.SetFloat(BendPhaseId,phase);
            _bendBlock.SetFloat(BendWaveId,_gait.TailAmp*BendWavePixels/height);
            _bendBlock.SetFloat(BendTurnId,bendPixels/height);
            _body.SetPropertyBlock(_bendBlock);
            _shade.SetPropertyBlock(_bendBlock);
        }

        /// <summary>
        /// 헤엄 방식에 따른 이번 프레임 속도 배율, 어느 방식이든 평균은 약 1
        /// </summary>
        private float Effort(float beat)
        {
            // Group members share a rhythm so a school darts and turns together; seed adds a small lag.
            float offset = Repeat(GroupId*.618034f,1)+_seed*.008f;
            switch (_look.Motion)
            {
                case FishMotion.Darting:
                {
                    float c = Cycle(DartPeriod,offset,.9f);
                    return (.45f+1.9f*Exp(-6*c))/.766f;
                }
                case FishMotion.Lurking:
                {
                    float c = Cycle(LurkPeriod,offset,.6f);
                    float lunge = c > .75f ? Sin(PI*(c-.75f)/.25f) : 0;
                    return (.4f+2.6f*lunge)/.814f;
                }
                case FishMotion.Flowing:
                    return 1+.3f*Sin(_phase);
                case FishMotion.Gliding:
                    return 1+.2f*Sin(Time.time*.7f+_seed);
                case FishMotion.Cruising:
                    return 1+.08f*Sin(beat*2);
                default:
                    return 1+.19f*Sin(beat*2);
            }
        }

        /// <summary>
        /// 반복 주기 안의 위치 (0~1), 새 주기가 시작되면 무리 전체가 같은 쪽으로 방향을 틂
        /// </summary>
        private float Cycle(float period, float offset, float kick)
        {
            float t = Time.time/period+offset;
            int cycle = FloorToInt(t);
            if (cycle != _cycle)
            {
                if (_cycle != int.MinValue)
                {
                    float noise = Repeat(Sin(GroupId*12.9898f+cycle*78.233f)*43758.547f,1);
                    _heading += (noise-.5f)*kick;
                }
                _cycle = cycle;
            }
            return t-cycle;
        }

        private void Swim(float dt, float beat, bool idle, float u)
        {
            if (idle)
            {
                float p = beat*.78f+_seed;
                transform.position = Rect.NormalizedToPoint(_cat.Water,_anchor)+new Vector2(13*Sin(p),-10*Cos(p))*u;
                _heading = Atan2(-10*Sin(p),13*Cos(p));
                return;
            }
            Rect b = _cat.Water;
            Vector2 pos = transform.position;
            float Edge(float distance) => Clamp01(1-distance/(35*u));
            Vector2 steer = new(Edge(pos.x-b.xMin)-Edge(b.xMax-pos.x),Edge(b.yMax-pos.y)-Edge(pos.y-b.yMin));
            Vector2 away = new(pos.x-_cat.Position.x,1.19f*(_cat.Position.y-pos.y+64*u));
            float gap = away.magnitude;
            if (!_cat.IsDashing && gap>0 && gap<145*u)
            {
                steer += away*(Clamp01((145*u-gap)/(40*u))/gap);
                if (gap<110*u) pos += new Vector2(away.x,-away.y/1.19f)*(Min(1,dt*5)*(110*u-gap)/gap);
            }
            // Separation is world space; steering uses a y-down heading space.
            steer += new Vector2(Separation.x,-Separation.y)*1.4f;
            steer += new Vector2(Flock.x,-Flock.y);
            pos += Separation*(u*dt*16);
            float strength = steer.magnitude;
            float turn = strength>.025f ? Wrap(Atan2(steer.y,steer.x)-_heading) : 0;
            _heading += dt*(Clamp(turn*strength*3,-_gait.TurnLimit,_gait.TurnLimit)+.36f*_gait.Wander*Sin(beat*1.53f));
            // Members ahead of their school ease off, stragglers catch up.
            float match = 1+FlockSpeedMatch*Clamp(Vector2.Dot(Direction,FlockPull),-1,1);
            pos += Direction*(u*dt*_pace*match*_effort);
            transform.position = new Vector2(Clamp(pos.x,b.xMin,b.xMax),Clamp(pos.y,b.yMin,b.yMax));
        }

        public void BeginCatch(Transform anchor)
        {
            _state = State.Flying;
            _timer = 0;
            _from = transform.position;
            _catcher = anchor;
            _height = 82+Random.value*50;
            _sign = Random.value>.5f ? 1 : -1;
            _body.sortingOrder = 11;
            _tail.sortingOrder = 10;
            _body.color = _tail.color = new Color(Tint.r,Tint.g,Tint.b,1);
            _glint.Hide();
            _shade.enabled = _shadeTail.enabled = _wake.enabled = _glow.enabled = false;
        }

        public void BeginLeave()
        {
            if (!IsCatchable) return;
            _state = State.Leaving;
            _timer = 0;
        }

        public void ResetForPool() => _catcher = null;
    }
}
