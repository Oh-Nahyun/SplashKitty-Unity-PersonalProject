using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 앞발로 찰박한 자리에서 튀는 물보라. 수면, 앞발 뒤쪽, 앞발 앞쪽 세 겹으로 나눠 그림
    /// </summary>
    internal sealed class PawSplash : MonoBehaviour
    {
        /// <summary>
        /// 수면에 퍼지는 물결과 거품 셰이더 리소스 경로
        /// </summary>
        private const string SurfaceShaderPath = "Pond/PawSplashSurface";

        /// <summary>
        /// 튀어 오르는 물 셰이더 리소스 경로
        /// </summary>
        private const string AirShaderPath = "Pond/PawSplashAir";

        /// <summary>
        /// 수면 정렬 순서 (물고기와 튜브 물결보다 위, 고양이보다 아래)
        /// </summary>
        private const int SurfaceOrder = 5;

        /// <summary>
        /// 앞발 뒤쪽 정렬 순서. 고양이 묶음 안에서 튜브와 같고, 튜브보다 카메라에 조금 가까움
        /// </summary>
        private const int BackOrder = 4;

        /// <summary>
        /// 앞발 앞쪽 정렬 순서 (고양이보다 위)
        /// </summary>
        private const int FrontOrder = 10;

        /// <summary>
        /// 같은 정렬 순서의 튜브 물결보다 나중에 그려지도록 카메라에 가깝게 두는 깊이
        /// </summary>
        private const float SurfaceDepth = .5f;

        /// <summary>
        /// 앞발 뒤쪽 물이 튜브보다 카메라에 가까운 정도
        /// </summary>
        private const float BackDepthOffset = .002f;

        /// <summary>
        /// 수면의 물결과 거품이 모두 사라지는 시간 (초, 셰이더와 같음)
        /// </summary>
        private const float SurfaceDuration = 1.25f;

        /// <summary>
        /// 부서지는 물살이 사라지는 시간 (초, 셰이더와 같음)
        /// </summary>
        private const float FrothDuration = .58f;

        /// <summary>
        /// 물보라가 많이 겹쳤을 때 빨리 흩어지기 시작하는 시점 (초). 그 전의 튀어 오르는 모습은 늘 같은 속도로 보임
        /// </summary>
        private const float CrowdFadeStart = .4f;

        /// <summary>
        /// 고양이 한 마리가 동시에 낼 수 있는 물보라 수 (넘으면 가장 오래된 것을 다시 씀)
        /// </summary>
        private const int MaxSplashes = 8;

        /// <summary>
        /// 물 왕관 갈래 최대 수 (셰이더와 같음)
        /// </summary>
        private const int MaxTongues = 11;

        /// <summary>
        /// 물방울 최대 수 (셰이더와 같음)
        /// </summary>
        private const int MaxDrops = 14;

        /// <summary>
        /// 비스듬히 내려다본 물 표면의 세로 비율 (셰이더와 같음)
        /// </summary>
        private const float SurfaceAspect = .64f;

        /// <summary>
        /// 물 왕관이 가장 높이 솟는 시점 (왕관 시간의 비율)
        /// </summary>
        private const float CrownPeak = .36f;

        /// <summary>
        /// 물 왕관 높이 가운데 갈래 없이 이어진 물막의 비율
        /// </summary>
        private const float CrownWall = .42f;

        /// <summary>
        /// 갈래가 앞발 앞쪽에 속하는 방향의 경계 (세로 방향 성분)
        /// </summary>
        private const float FrontTongueLimit = .12f;

        /// <summary>
        /// 물방울이 앞발 앞쪽에 속하는 떨어질 자리의 경계 (찰박 반경 배율)
        /// </summary>
        private const float FrontDropLimit = .1f;

        /// <summary>
        /// 고양이 얼굴을 가리지 않도록 낮춘 앞쪽 물방울의 높이 배율
        /// </summary>
        private const float FrontDropHeight = .62f;

        /// <summary>
        /// 물방울을 고르게 흩뿌리는 간격 (황금비, 바퀴)
        /// </summary>
        private const float DropTurn = .618034f;

        /// <summary>
        /// 물방울이 떨어진 자리의 고리가 퍼지는 시간 (초)
        /// </summary>
        private const float RingDuration = .5f;

        /// <summary>
        /// 물방울을 덮는 사각형의 크기 (물방울 반지름 배율)
        /// </summary>
        private const float DropExtent = 3.6f;

        /// <summary>
        /// 갈래가 물막과 부드럽게 이어지느라 제 굵기보다 멀리 영향을 주는 거리 (찰박 반경 배율)
        /// </summary>
        private const float TongueReach = .25f;

        /// <summary>
        /// 튀는 물을 그리는 사각형의 여유 (찰박 반경 배율)
        /// </summary>
        private const float AirMargin = .3f;

        /// <summary>
        /// 물방울이 떠 있는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 DropLifeRange = new(.36f, .66f);

        /// <summary>
        /// 물방울이 솟는 높이 범위 (찰박 반경 배율)
        /// </summary>
        private static readonly Vector2 DropHeightRange = new(.55f, 1.35f);

        /// <summary>
        /// 물방울이 날아가는 거리 범위 (찰박 반경 배율)
        /// </summary>
        private static readonly Vector2 DropReachRange = new(1f, 1.9f);

        private static readonly int OriginId = Shader.PropertyToID("_Origin");
        private static readonly int SplashId = Shader.PropertyToID("_Splash");
        private static readonly int RingsId = Shader.PropertyToID("_Rings");
        private static readonly int RingCountId = Shader.PropertyToID("_RingCount");
        private static readonly int SideId = Shader.PropertyToID("_Side");
        private static readonly int CrownId = Shader.PropertyToID("_Crown");
        private static readonly int TonguesId = Shader.PropertyToID("_Tongues");
        private static readonly int TongueShapesId = Shader.PropertyToID("_TongueShapes");
        private static readonly int TongueCountId = Shader.PropertyToID("_TongueCount");
        private static readonly int DropsId = Shader.PropertyToID("_Drops");
        private static readonly int DropDirectionsId = Shader.PropertyToID("_DropDirections");
        private static readonly int DropCountId = Shader.PropertyToID("_DropCount");

        /// <summary>
        /// 셰이더에 넘길 값 (매번 새로 만들지 않고 다시 씀)
        /// </summary>
        private static readonly Vector4[] Rings = new Vector4[MaxDrops];
        private static readonly Vector4[] Tongues = new Vector4[MaxTongues];
        private static readonly Vector4[] TongueShapes = new Vector4[MaxTongues];
        private static readonly Vector4[] Drops = new Vector4[MaxDrops];
        private static readonly Vector4[] DropDirections = new Vector4[MaxDrops];

        /// <summary>
        /// 모든 물보라가 함께 쓰는 머티리얼
        /// </summary>
        private static Material _surfaceMaterial, _airMaterial;

        /// <summary>
        /// 겹마다 셰이더에 값을 넘기는 상자. 그릴 때마다 모두 새로 채우므로 모든 물보라가 함께 씀
        /// </summary>
        private static MaterialPropertyBlock _surfaceBlock, _airBlock;

        /// <summary>
        /// 찰박 한 번이 남기는 물보라
        /// </summary>
        private sealed class Splash
        {
            public SpriteRenderer Surface, Back, Front;
            public PawSplashStyle Style;
            public Vector2 Point;
            public float Radius;
            public float Age;
            public float Seed;
            public bool IsActive;

            /// <summary>
            /// 갈래마다 뻗는 방향(xy)과 높이를 정하는 무작위 값(z)
            /// </summary>
            public readonly Vector3[] Tongues = new Vector3[MaxTongues];

            /// <summary>
            /// 물방울마다 날아가는 길
            /// </summary>
            public readonly DropPath[] Drops = new DropPath[MaxDrops];
        }

        /// <summary>
        /// 물방울 하나가 날아가는 길 (찰박 반경 배율)
        /// </summary>
        private readonly struct DropPath
        {
            public readonly Vector2 Direction, Landing;
            public readonly float Reach, Height, Life, Size;
            public readonly bool IsFront;

            // random: 물방울마다 다른 무작위 값 (x: 각도와 크기, y: 높이와 수명, z: 거리)
            public DropPath(PawSplashStyle style, int index, float spin, Vector3 random)
            {
                float angle = (index * DropTurn + random.x * .09f) * Mathf.PI * 2 + spin * 2;

                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * SurfaceAspect);
                Reach = Mathf.Lerp(DropReachRange.x, DropReachRange.y, random.z) * Mathf.Lerp(1, style.Width, .6f);
                Height = Mathf.Lerp(DropHeightRange.x, DropHeightRange.y, random.y)
                    * Mathf.Lerp(.62f, .95f, (style.Height - .45f) * 1.8f);
                Life = Mathf.Lerp(DropLifeRange.x, DropLifeRange.y, random.y);
                Size = style.DropSize * Mathf.Lerp(.65f, 1.25f, random.x * random.x + random.z * .3f);
                Landing = Direction * Reach;
                IsFront = Landing.y < FrontDropLimit;
                if (IsFront) Height *= FrontDropHeight;
            }
        }

        /// <summary>
        /// 모든 고양이의 보이는 물보라 수
        /// </summary>
        private static int _activeCount;

        private readonly List<Splash> _splashes = new();

        /// <summary>
        /// 물보라를 냄. point: 찰박한 자리, radius: 찰박 반경 (월드)
        /// </summary>
        public void Play(Vector2 point, float radius, PawSplashStyle style)
        {
            if (!Prepare()) return;

            Splash splash = Rent();
            splash.Style = style;
            splash.Point = point;
            splash.Radius = radius;
            splash.Age = 0;
            splash.Seed = Random.Range(0f, 40f);
            if (!splash.IsActive) _activeCount++;
            splash.IsActive = true;

            // 갈래와 물방울이 시작하는 각도 (rad)
            float spin = Random.Range(0f, Mathf.PI * 2);
            for (int i = 0; i < style.Tongues; i++)
            {
                float angle = (i + .6f * Random.value) / style.Tongues * Mathf.PI * 2 + spin;
                splash.Tongues[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), Random.value);
            }
            for (int i = 0; i < style.Drops; i++)
            {
                splash.Drops[i] = new DropPath(style, i, spin, new Vector3(Random.value, Random.value, Random.value));
            }
        }

        /// <summary>
        /// 물보라를 한 프레임 진행. 고양이가 자리를 옮긴 뒤에 불러야 뒤쪽 물이 찰박한 자리에 남음
        /// </summary>
        public void Tick(float deltaTime)
        {
            foreach (Splash splash in _splashes)
            {
                if (!splash.IsActive) continue;

                splash.Age += splash.Age < CrowdFadeStart ? deltaTime : deltaTime * WaterCrowd.FadeSpeed(_activeCount);
                splash.IsActive = splash.Age < SurfaceDuration;
                if (!splash.IsActive) _activeCount--;
                bool isAirborne = splash.Age < Mathf.Max(FrothDuration, DropLifeRange.y);

                splash.Surface.enabled = splash.IsActive;
                splash.Front.enabled = isAirborne && DrawAir(splash, true);
                splash.Back.enabled = isAirborne && DrawAir(splash, false);
                if (splash.IsActive) DrawSurface(splash);
            }
        }

        private void DrawSurface(Splash splash)
        {
            // 물결이 퍼진 만큼만 덮음
            float extent = 1.1f + 1.8f * (1 - Mathf.Exp(-2.6f * splash.Age));
            int count = 0;

            for (int i = 0; i < splash.Style.Drops; i++)
            {
                ref readonly DropPath path = ref splash.Drops[i];
                float k = (splash.Age - path.Life) / RingDuration;
                if (k is <= 0 or >= 1) continue;

                float radius = .05f + .28f * (1 - (1 - k) * (1 - k));
                Vector2 landing = path.Landing;
                Rings[count++] = new Vector4(landing.x, landing.y, radius, (1 - k) * .6f);
                extent = Mathf.Max(extent, Mathf.Abs(landing.x) + radius + .05f);
            }

            Place(splash.Surface, splash, Vector2.zero, new Vector2(extent, extent * SurfaceAspect) * 2, SurfaceDepth);
            Begin(_surfaceBlock, splash);
            _surfaceBlock.SetVectorArray(RingsId, Rings);
            _surfaceBlock.SetFloat(RingCountId, count);
            splash.Surface.SetPropertyBlock(_surfaceBlock);
        }

        // 그릴 것이 없으면 false
        private bool DrawAir(Splash splash, bool isFront)
        {
            SpriteRenderer layer = isFront ? splash.Front : splash.Back;
            Bounds area = default;

            Begin(_airBlock, splash);
            _airBlock.SetFloat(SideId, isFront ? 1 : -1);
            bool hasDrops = AddDrops(splash, isFront, ref area);
            AddCrown(splash, isFront, ref area);
            if (splash.Age < FrothDuration)
            {
                // 부서지는 물살이 퍼지는 넓이
                area.Encapsulate(new Vector3(-1.6f, isFront ? -1.1f : 0));
                area.Encapsulate(new Vector3(1.6f, 1.1f));
            }
            else if (!hasDrops)
            {
                return false;
            }
            area.Expand(AirMargin);

            float depth = isFront ? 0 : transform.position.z - BackDepthOffset;
            Place(layer, splash, area.center, area.size, depth);
            layer.SetPropertyBlock(_airBlock);
            return true;
        }

        private static void AddCrown(Splash splash, bool isFront, ref Bounds area)
        {
            PawSplashStyle style = splash.Style;
            float k = splash.Age / style.Duration;
            int count = 0;

            if (k < 1)
            {
                float rise = k < CrownPeak
                    ? Mathf.Sin(k / CrownPeak * Mathf.PI * .5f)
                    : Mathf.Pow(1 - (k - CrownPeak) / (1 - CrownPeak), 1.2f);
                float radius = (.34f + .62f * (1 - Mathf.Exp(-7 * splash.Age))) * style.Width;
                float height = style.Height * rise;
                float wall = height * CrownWall;
                float opacity = style.Opacity * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.7f, 1, k)));

                _airBlock.SetVector(CrownId, new Vector4(radius, wall, Mathf.Lerp(1, .6f, k), opacity));
                area.Encapsulate(new Vector3(radius * 1.2f, isFront ? -radius * SurfaceAspect : wall + radius * SurfaceAspect * 1.2f));
                area.Encapsulate(new Vector3(-radius * 1.2f, 0));
                for (int i = 0; i < style.Tongues; i++)
                {
                    Vector3 direction = splash.Tongues[i];
                    if (direction.y < FrontTongueLimit != isFront) continue;

                    Vector2 rim = new(direction.x * radius, direction.y * radius * SurfaceAspect);
                    float reach = height * Mathf.Lerp(.65f, 1.2f, direction.z) * (1 - .35f * Mathf.Clamp01(-direction.y));
                    Vector2 root = rim * 1.08f + Vector2.up * (wall * .7f);
                    Vector2 tip = rim * (1.22f + .38f * k) + Vector2.up * (wall * .5f + reach);
                    Vector2 middle = (root + tip) * .5f + new Vector2(-direction.x * .05f, .02f);

                    Tongues[count] = new Vector4(root.x, root.y, tip.x, tip.y);
                    TongueShapes[count] = new Vector4(middle.x, middle.y, .052f * Mathf.Lerp(.8f, 1.3f, direction.z),
                        Mathf.Max(Vector2.Distance(root, middle), Vector2.Distance(tip, middle)) + TongueReach);
                    area.Encapsulate(tip);
                    count++;
                }
            }
            else
            {
                _airBlock.SetVector(CrownId, Vector4.zero);
            }

            _airBlock.SetVectorArray(TonguesId, Tongues);
            _airBlock.SetVectorArray(TongueShapesId, TongueShapes);
            _airBlock.SetFloat(TongueCountId, count);
        }

        private static bool AddDrops(Splash splash, bool isFront, ref Bounds area)
        {
            int count = 0;

            for (int i = 0; i < splash.Style.Drops; i++)
            {
                ref readonly DropPath path = ref splash.Drops[i];
                float k = splash.Age / path.Life;
                if (k is <= .03f or >= 1 || path.IsFront != isFront) continue;

                const float start = .35f;
                float height = path.Height * 4;
                Vector2 place = path.Direction * Mathf.Lerp(start, path.Reach, k) + Vector2.up * (height * k * (1 - k));
                Vector2 velocity = path.Direction * (path.Reach - start) + Vector2.up * (height * (1 - 2 * k));
                float speed = velocity.magnitude, stretch = Mathf.Clamp01(speed / 4.5f);
                float size = path.Size * Mathf.SmoothStep(0, 1, k / .16f) * (1 - .25f * k);
                Bounds drop = new(place, Vector3.one * (size * DropExtent));

                Drops[count] = new Vector4(place.x, place.y, size, stretch);
                DropDirections[count] = new Vector4(velocity.x / speed, velocity.y / speed,
                    (1 + .6f * stretch) / (1 - .25f * stretch));
                if (count++ == 0) area = drop;
                else area.Encapsulate(drop);
            }

            _airBlock.SetVectorArray(DropsId, Drops);
            _airBlock.SetVectorArray(DropDirectionsId, DropDirections);
            _airBlock.SetFloat(DropCountId, count);
            return count > 0;
        }

        private static void Begin(MaterialPropertyBlock block, Splash splash)
        {
            block.SetVector(OriginId, new Vector4(splash.Point.x, splash.Point.y, splash.Radius));
            block.SetVector(SplashId, new Vector4(splash.Age, splash.Style.Foam, splash.Seed));
        }

        // center, size: 찰박 반경 배율. 고양이에 붙은 겹도 월드 크기와 방향이 같도록 되돌림
        private static void Place(SpriteRenderer layer, Splash splash, Vector2 center, Vector2 size, float depth)
        {
            Transform layerTransform = layer.transform;
            Vector2 position = splash.Point + center * splash.Radius;
            float parentScale = layerTransform.parent ? layerTransform.parent.lossyScale.x : 1;
            Vector2 localSize = size * (splash.Radius / parentScale);

            PondArt.Place(layer, PondArt.Blank, localSize.x, localSize.y);
            layerTransform.SetPositionAndRotation(new Vector3(position.x, position.y, depth), Quaternion.identity);
        }

        private Splash Rent()
        {
            Splash oldest = null;
            foreach (Splash splash in _splashes)
            {
                if (!splash.IsActive) return splash;
                if (oldest == null || splash.Age > oldest.Age) oldest = splash;
            }

            if (_splashes.Count >= MaxSplashes) return oldest;

            // 수면과 앞쪽은 고양이와 상관없이 남도록 부모에, 뒤쪽은 앞발과 튜브 사이에 끼도록 고양이에 붙임
            Splash added = new()
            {
                Surface = CreateLayer(transform.parent, "PawSplashSurface", SurfaceOrder, _surfaceMaterial),
                Back = CreateLayer(transform, "PawSplashBack", BackOrder, _airMaterial),
                Front = CreateLayer(transform.parent, "PawSplashFront", FrontOrder, _airMaterial),
            };
            _splashes.Add(added);
            return added;
        }

        private static SpriteRenderer CreateLayer(Transform parent, string label, int order, Material material)
        {
            SpriteRenderer layer = PondArt.Layer(parent, label, order);
            layer.sharedMaterial = material;
            layer.enabled = false;
            return layer;
        }

        private static bool Prepare()
        {
            SplashNoise.Prepare();
            if (_surfaceMaterial && _airMaterial) return true;

            Shader surface = Resources.Load<Shader>(SurfaceShaderPath);
            Shader air = Resources.Load<Shader>(AirShaderPath);
            if (!surface || !air) return false;

            _surfaceMaterial = new Material(surface);
            _airMaterial = new Material(air);
            _surfaceBlock ??= new MaterialPropertyBlock();
            _airBlock ??= new MaterialPropertyBlock();
            return true;
        }

        private void OnDestroy()
        {
            foreach (Splash splash in _splashes)
            {
                if (splash.IsActive) _activeCount--;
                if (splash.Surface) Destroy(splash.Surface.gameObject);
                if (splash.Front) Destroy(splash.Front.gameObject);
            }
        }
    }
}
