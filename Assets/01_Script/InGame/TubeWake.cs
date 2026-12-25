using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 튜브가 물을 가르며 이동할 때 양옆으로 일었다가 흩어지는 옅은 물거품
    /// </summary>
    internal sealed class TubeWake : MonoBehaviour
    {
        /// <summary>
        /// 물살 셰이더 리소스 경로
        /// </summary>
        private const string ShaderPath = "Pond/TubeWake";

        /// <summary>
        /// 물살 정렬 순서 (물고기와 물 표면보다 위, 연잎과 고양이보다 아래)
        /// </summary>
        private const int WakeOrder = 5;

        /// <summary>
        /// 같은 정렬 순서의 튜브 물결보다 먼저 그려지도록 카메라에서 밀어 두는 거리
        /// </summary>
        private const float BackDepth = 2f;

        /// <summary>
        /// 도착한 뒤 물살이 모두 사라지는 시간 (초, 셰이더의 사라짐 구간과 같음)
        /// </summary>
        private const float FadeTime = 1.25f;

        /// <summary>
        /// 고양이 한 마리가 동시에 남길 수 있는 물살 수 (넘으면 가장 오래된 물살을 다시 씀)
        /// </summary>
        private const int MaxTrails = 8;

        /// <summary>
        /// 비스듬히 내려다본 물 표면의 세로 비율 (셰이더와 같음)
        /// </summary>
        private const float SurfaceAspect = .62f;

        /// <summary>
        /// 이동 경로 둘레로 물살과 물방울이 퍼지는 여유 (튜브 좌표)
        /// </summary>
        private const float Margin = 220f;

        /// <summary>
        /// 이동 거리에 비례해 뒤쪽 물살이 벌어지는 여유 비율
        /// </summary>
        private const float SpreadMargin = .18f;

        /// <summary>
        /// 이동할 때마다 거품 모양이 달라지도록 씨앗을 벌리는 간격
        /// </summary>
        private const float SeedStep = 3f;

        /// <summary>
        /// 씨앗이 되풀이되기까지의 이동 횟수
        /// </summary>
        private const int SeedCount = 32;

        /// <summary>
        /// 한 물살을 밀어낼 수 있는 더 나중 물살 수 (셰이더와 같음)
        /// </summary>
        private const int MaxSweeps = 8;

        /// <summary>
        /// 도착한 뒤 물살이 양옆으로 더 벌어지는 폭 (튜브 좌표, 셰이더와 같음)
        /// </summary>
        private const float RestSpread = 40f;

        /// <summary>
        /// 이동 한 번에 튀는 물방울 수 (셰이더와 같음)
        /// </summary>
        private const int DropCount = 18;

        /// <summary>
        /// 물방울이 튀기 시작하는 이동 경로 구간 (0: 출발, 1: 도착)
        /// </summary>
        private static readonly Vector2 DropPathRange = new(.18f, 1.05f);

        /// <summary>
        /// 물방울이 떠 있는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 DropLifeRange = new(.45f, .8f);

        /// <summary>
        /// 물방울 반지름 범위 (튜브 좌표)
        /// </summary>
        private static readonly Vector2 DropRadiusRange = new(2f, 5.2f);

        /// <summary>
        /// 물방울이 튜브 옆에서 바깥으로 튀는 거리 범위 (튜브 좌표)
        /// </summary>
        private static readonly Vector2 DropThrowRange = new(50f, 125f);

        /// <summary>
        /// 물방울이 튀기 시작하는 옆 거리 (튜브 좌표)
        /// </summary>
        private const float DropSide = 80f;

        /// <summary>
        /// 물방울이 진행 방향으로 끌려가는 거리 (튜브 좌표)
        /// </summary>
        private const float DropDrift = 30f;

        private static readonly int OriginId = Shader.PropertyToID("_Origin");
        private static readonly int HeadId = Shader.PropertyToID("_Head");
        private static readonly int DashId = Shader.PropertyToID("_Dash");
        private static readonly int DropletsId = Shader.PropertyToID("_Droplets");
        private static readonly int DropletCountId = Shader.PropertyToID("_DropletCount");
        private static readonly int SweepPathId = Shader.PropertyToID("_SweepPath");
        private static readonly int SweepShapeId = Shader.PropertyToID("_SweepShape");
        private static readonly int SweepCountId = Shader.PropertyToID("_SweepCount");

        /// <summary>
        /// 셰이더에 넘길 물방울 자리 (매번 새로 만들지 않고 다시 씀)
        /// </summary>
        private static readonly Vector4[] Droplets = new Vector4[DropCount];

        /// <summary>
        /// 셰이더에 넘길, 이 물살 위를 나중에 지나간 튜브의 경로와 모양 (매번 새로 만들지 않고 다시 씀)
        /// </summary>
        private static readonly Vector4[] SweepPaths = new Vector4[MaxSweeps];
        private static readonly Vector4[] SweepShapes = new Vector4[MaxSweeps];

        /// <summary>
        /// 모든 고양이의 보이는 물살 (먼저 생긴 순서)
        /// </summary>
        private static readonly List<Trail> Visible = new();

        /// <summary>
        /// 모든 물살이 함께 쓰는 머티리얼
        /// </summary>
        private static Material _material;

        /// <summary>
        /// 다음 물살이 받을 씨앗 번호
        /// </summary>
        private static int _nextSeed;

        /// <summary>
        /// 이동 한 번이 남기는 물살
        /// </summary>
        private sealed class Trail
        {
            public SpriteRenderer Renderer;
            public Vector2 Start;
            public Vector2 Head;
            public float Duration;
            public float Age;
            public float Seed;
            public float Unit;

            /// <summary>
            /// 물살을 그리는 사각형의 월드 범위
            /// </summary>
            public Rect Area;

            /// <summary>
            /// 물방울마다 다른 무작위 값 (x: 튀는 자리, y: 크기와 수명, z: 튀는 거리)
            /// </summary>
            public readonly Vector3[] Drops = new Vector3[DropCount];
        }

        private readonly List<Trail> _trails = new();
        private MaterialPropertyBlock _block;

        /// <summary>
        /// 튜브를 따라가고 있는 물살 (이동 중이 아니면 없음)
        /// </summary>
        private Trail _current;

        public void Begin(Vector2 start, float duration)
        {
            if (!Prepare()) return;

            _current = Rent();
            _current.Start = _current.Head = start;
            _current.Duration = duration;
            _current.Age = 0;
            _current.Seed = _nextSeed * SeedStep;
            _nextSeed = (_nextSeed + 1) % SeedCount;
            _current.Area = new Rect(start, Vector2.zero);
            Visible.Remove(_current);
            Visible.Add(_current);
            for (int i = 0; i < DropCount; i++)
            {
                _current.Drops[i] = new Vector3(Random.value, Random.value, Random.value);
            }
        }

        /// <summary>
        /// 물살을 한 프레임 진행. head: 튜브 둘레 물결의 중심, unit: 튜브 좌표 1의 월드 크기
        /// </summary>
        public void Tick(Vector2 head, float unit, bool isMoving, float deltaTime)
        {
            if (_current != null)
            {
                _current.Head = head;
                if (!isMoving) _current = null;
            }

            foreach (Trail trail in _trails)
            {
                if (!trail.Renderer.enabled) continue;

                // 도착한 뒤에는 물살이 많이 겹칠수록 빨리 흩어짐
                trail.Age += trail.Age < trail.Duration ? deltaTime : deltaTime * WaterCrowd.FadeSpeed(Visible.Count);
                trail.Unit = unit;
                if (trail.Age < trail.Duration + FadeTime) Draw(trail);
                else Hide(trail);
            }
        }

        private static void Hide(Trail trail)
        {
            if (trail.Renderer) trail.Renderer.enabled = false;
            Visible.Remove(trail);
        }

        private void Draw(Trail trail)
        {
            float unit = trail.Unit;
            Vector2 path = trail.Head - trail.Start;
            Vector2 surface = new(path.x / unit, path.y / (unit * SurfaceAspect));
            float reach = surface.magnitude;
            float progress = Mathf.SmoothStep(0, 1, trail.Age / trail.Duration);
            float length = Mathf.Max(1, progress > .001f ? reach / progress : reach);
            float margin = (Margin + reach * SpreadMargin) * unit;
            Vector2 center = (trail.Start + trail.Head) * .5f;

            Vector2 size = new(Mathf.Abs(path.x) + 2 * margin, Mathf.Abs(path.y) + 2 * margin * SurfaceAspect);

            trail.Area = new Rect(center - size * .5f, size);
            PondArt.Place(trail.Renderer, PondArt.Blank, size.x, size.y);
            trail.Renderer.transform.position = new Vector3(center.x, center.y, BackDepth);

            _block ??= new MaterialPropertyBlock();
            trail.Renderer.GetPropertyBlock(_block);
            _block.SetVector(OriginId, new Vector4(trail.Start.x, trail.Start.y, unit));
            _block.SetVector(HeadId, surface);
            _block.SetVector(DashId, new Vector4(trail.Age, trail.Duration, trail.Seed));
            _block.SetFloat(DropletCountId, PlaceDroplets(trail, length));
            _block.SetVectorArray(DropletsId, Droplets);
            _block.SetFloat(SweepCountId, CollectSweeps(trail));
            _block.SetVectorArray(SweepPathId, SweepPaths);
            _block.SetVectorArray(SweepShapeId, SweepShapes);
            trail.Renderer.SetPropertyBlock(_block);
        }

        /// <summary>
        /// 이 물살보다 나중에 생겨 위를 지나간 물살을 최근 것부터 모음
        /// </summary>
        private static int CollectSweeps(Trail trail)
        {
            int count = 0;
            for (int i = Visible.Count - 1; i >= 0 && count < MaxSweeps && Visible[i] != trail; i--)
            {
                Trail newer = Visible[i];
                if (newer.Unit <= 0 || !newer.Area.Overlaps(trail.Area)) continue;

                Vector2 path = newer.Head - newer.Start;
                Vector2 surface = new(path.x / newer.Unit, path.y / (newer.Unit * SurfaceAspect));
                float reach = surface.magnitude;
                Vector2 forward = reach > .001f ? surface / reach : Vector2.up;
                float spread = RestSpread * (1 - Mathf.Exp(-2 * Mathf.Max(0, newer.Age - newer.Duration)));
                SweepPaths[count] = new Vector4(newer.Start.x, newer.Start.y, newer.Unit, reach);
                SweepShapes[count] = new Vector4(forward.x, forward.y, spread);
                count++;
            }

            return count;
        }

        /// <summary>
        /// 떠 있는 물방울의 자리를 앞에서부터 채우고 수를 돌려줌
        /// </summary>
        private static int PlaceDroplets(Trail trail, float length)
        {
            int count = 0;
            for (int i = 0; i < DropCount; i++)
            {
                Vector3 random = trail.Drops[i];
                float path = Mathf.Lerp(DropPathRange.x, DropPathRange.y, random.x);
                // 튜브는 천천히 출발해 천천히 멈추므로, 그 자리를 지난 시각을 거꾸로 구함
                float passed = .5f - Mathf.Sin(Mathf.Asin(1 - 2 * Mathf.Clamp01(path)) / 3);
                float k = (trail.Age - passed * trail.Duration) / Mathf.Lerp(DropLifeRange.x, DropLifeRange.y, random.y);
                if (k is < 0 or >= 1) continue;

                float side = DropSide + Mathf.Lerp(DropThrowRange.x, DropThrowRange.y, random.z) * (1 - (1 - k) * (1 - k));
                Droplets[count++] = new Vector4(i % 2 == 0 ? -side : side, path * length + DropDrift * k,
                    Mathf.Lerp(DropRadiusRange.x, DropRadiusRange.y, random.y) * (1 - k * k));
            }

            return count;
        }

        private Trail Rent()
        {
            Trail oldest = null;
            foreach (Trail trail in _trails)
            {
                if (!trail.Renderer.enabled)
                {
                    trail.Renderer.enabled = true;
                    return trail;
                }

                if (oldest == null || trail.Age > oldest.Age) oldest = trail;
            }

            if (_trails.Count >= MaxTrails) return oldest;

            // 지나간 자리에 남아야 하므로 고양이가 아니라 고양이의 부모에 붙임
            Trail added = new() { Renderer = PondArt.Layer(transform.parent, "TubeWake", WakeOrder) };
            added.Renderer.sharedMaterial = _material;
            _trails.Add(added);
            return added;
        }

        private static bool Prepare()
        {
            SplashNoise.Prepare();
            if (_material) return true;

            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (!shader) return false;

            _material = new Material(shader);
            return true;
        }

        private void OnDestroy()
        {
            foreach (Trail trail in _trails)
            {
                Hide(trail);
                if (trail.Renderer) Destroy(trail.Renderer.gameObject);
            }
        }
    }
}
