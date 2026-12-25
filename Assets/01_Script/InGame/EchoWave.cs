using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 공명이 터질 때 퍼지는 금빛 고리와 도는 물살, 튀는 방울과 별. 수면과 고양이 앞쪽 두 겹으로 나눠 그림
    /// </summary>
    internal sealed class EchoWave : MonoBehaviour
    {
        /// <summary>
        /// 수면에 퍼지는 고리와 물살 셰이더 리소스 경로
        /// </summary>
        private const string SurfaceShaderPath = "Pond/EchoWaveSurface";

        /// <summary>
        /// 고양이 앞으로 튀는 방울과 별 셰이더 리소스 경로
        /// </summary>
        private const string FrontShaderPath = "Pond/EchoWaveFront";

        /// <summary>
        /// 수면 정렬 순서 (찰박 물보라의 수면보다 위, 고양이보다 아래)
        /// </summary>
        private const int SurfaceOrder = 6;

        /// <summary>
        /// 앞쪽 정렬 순서 (고양이와 찰박 물보라보다 위)
        /// </summary>
        private const int FrontOrder = 11;

        /// <summary>
        /// 공명 전체의 불투명도 (물결의 일렁임 제외, 별은 조금 더 진함)
        /// </summary>
        private const float Opacity = .8f;

        /// <summary>
        /// 물고기를 잡는 반경 대비 보이는 크기
        /// </summary>
        private const float VisualScale = .85f;

        /// <summary>
        /// 모두 사라지는 시간 (초)
        /// </summary>
        private const float Duration = 1.15f;

        /// <summary>
        /// 동시에 보일 수 있는 공명 수 (넘으면 가장 오래된 것을 다시 씀)
        /// </summary>
        private const int MaxWaves = 6;

        /// <summary>
        /// 튀는 방울 수 (셰이더와 같음)
        /// </summary>
        private const int DropCount = 22;

        /// <summary>
        /// 튀는 별 수 (셰이더와 같음)
        /// </summary>
        private const int StarCount = 10;

        /// <summary>
        /// 빛 알갱이 수 (셰이더와 같음)
        /// </summary>
        private const int MoteCount = 18;

        /// <summary>
        /// 공명 고리의 세로 비율 (셰이더와 같음)
        /// </summary>
        private const float SurfaceAspect = .85f;

        /// <summary>
        /// 별이 튀는 자리의 세로 비율
        /// </summary>
        private const float StarAspect = .92f;

        /// <summary>
        /// 방울과 별이 고양이 앞쪽에 속하는 방향의 경계 (세로 방향 성분)
        /// </summary>
        private const float FrontLimit = .1f;

        /// <summary>
        /// 방울과 별을 이웃끼리 떨어뜨려 흩뿌리는 간격 (개수와 서로소)
        /// </summary>
        private const int ScatterStep = 3;

        /// <summary>
        /// 빛 알갱이를 고르게 흩뿌리는 각도 (황금각, rad)
        /// </summary>
        private const float MoteTurn = 2.39996f;

        /// <summary>
        /// 방울이 떨어진 자리의 고리가 퍼지는 시간 (초)
        /// </summary>
        private const float RingDuration = .32f;

        /// <summary>
        /// 방울과 별 가운데에서 둘레로 두는 여유 (공명 반경 배율)
        /// </summary>
        private const float Margin = .2f;

        /// <summary>
        /// 고리 바깥으로 물결과 빛살, 물살이 나가는 거리 (공명 반경 배율)
        /// </summary>
        private const float SurfaceSpread = .45f;

        /// <summary>
        /// 물살마다 도는 반지름 (공명 반경 배율). 마지막은 반대로 돎
        /// </summary>
        private static readonly float[] SwooshRadii = { .62f, .9f, 1.17f, .4f };

        private static readonly int OriginId = Shader.PropertyToID("_Origin");
        private static readonly int SplashId = Shader.PropertyToID("_Splash");
        private static readonly int FrontId = Shader.PropertyToID("_Front");
        private static readonly int DropsId = Shader.PropertyToID("_Drops");
        private static readonly int DropCountId = Shader.PropertyToID("_DropCount");
        private static readonly int StarsId = Shader.PropertyToID("_Stars");
        private static readonly int StarCountId = Shader.PropertyToID("_StarCount");
        private static readonly int SwooshesId = Shader.PropertyToID("_Swooshes");
        private static readonly int SwooshShapesId = Shader.PropertyToID("_SwooshShapes");
        private static readonly int SwooshCountId = Shader.PropertyToID("_SwooshCount");
        private static readonly int MotesId = Shader.PropertyToID("_Motes");
        private static readonly int MoteCountId = Shader.PropertyToID("_MoteCount");
        private static readonly int RingsId = Shader.PropertyToID("_Rings");
        private static readonly int RingCountId = Shader.PropertyToID("_RingCount");

        /// <summary>
        /// 셰이더에 넘길 값 (매번 새로 만들지 않고 다시 씀)
        /// </summary>
        private static readonly Vector4[] Drops = new Vector4[DropCount];
        private static readonly Vector4[] Stars = new Vector4[StarCount];
        private static readonly Vector4[] Swooshes = new Vector4[SwooshRadii.Length];
        private static readonly Vector4[] SwooshShapes = new Vector4[SwooshRadii.Length];
        private static readonly Vector4[] Motes = new Vector4[MoteCount];
        private static readonly Vector4[] Rings = new Vector4[DropCount];

        /// <summary>
        /// 모든 공명이 함께 쓰는 머티리얼
        /// </summary>
        private static Material _surfaceMaterial, _frontMaterial;

        /// <summary>
        /// 공명 한 번
        /// </summary>
        private sealed class Wave
        {
            public SpriteRenderer Surface, Front;
            public Vector2 Point;
            public float Radius;
            public float Age;
            public float Seed;
            public bool IsActive;

            /// <summary>
            /// 방울, 별, 알갱이마다 다른 무작위 값
            /// </summary>
            public readonly Vector3[] Drops = new Vector3[DropCount];
            public readonly Vector3[] Stars = new Vector3[StarCount];
            public readonly Vector2[] Motes = new Vector2[MoteCount];
        }

        /// <summary>
        /// 방울 하나가 튀는 길 (공명 반경 배율)
        /// </summary>
        private readonly struct DropPath
        {
            private const float Drift = .12f;
            public readonly Vector2 Direction;
            public readonly float Distance, Born, Life;

            public DropPath(Wave wave, int index)
            {
                Vector3 random = wave.Drops[index];
                float angle = (index + random.x * .8f) / DropCount * Mathf.PI * 2 * ScatterStep;

                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Distance = Mathf.Lerp(.25f, .98f, (index + .5f) / DropCount);
                // 고리가 지나간 순서대로 튀어 오름
                Born = .02f + Distance * .13f;
                Life = .46f + .2f * random.y;
            }

            public bool IsFront => Direction.y <= FrontLimit;
            public Vector2 At(float k) => Direction * (Distance + Drift * k);
        }

        private readonly List<Wave> _waves = new();
        private MaterialPropertyBlock _block;

        /// <summary>
        /// 공명을 냄. point: 터지는 자리, radius: 물고기를 잡는 반경 (월드)
        /// </summary>
        public void Play(Vector2 point, float radius)
        {
            if (!Prepare()) return;

            Wave wave = Rent();
            wave.Point = point;
            wave.Radius = radius * VisualScale;
            wave.Age = 0;
            wave.Seed = Random.Range(0f, 40f);
            wave.IsActive = true;
            for (int i = 0; i < DropCount; i++) wave.Drops[i] = new Vector3(Random.value, Random.value, Random.value);
            for (int i = 0; i < StarCount; i++) wave.Stars[i] = new Vector3(Random.value, Random.value, Random.value);
            for (int i = 0; i < MoteCount; i++) wave.Motes[i] = new Vector2(Random.value, Random.value);
        }

        private void LateUpdate()
        {
            foreach (Wave wave in _waves)
            {
                if (!wave.IsActive) continue;

                wave.Age += Time.deltaTime;
                wave.IsActive = wave.Age < Duration;
                wave.Surface.enabled = wave.Front.enabled = wave.IsActive;
                if (!wave.IsActive) continue;

                DrawSurface(wave);
                DrawFront(wave);
            }
        }

        private void DrawSurface(Wave wave)
        {
            float t = wave.Age;
            // 팡 하고 커진 뒤 천천히 조금 더 퍼짐
            float front = .86f * (1 - Mathf.Exp(-12 * t)) + .17f * (1 - Mathf.Exp(-3.2f * t));
            float extent = (front + SurfaceSpread) * 2;
            Bounds area = new(Vector3.zero, new Vector3(extent, extent * SurfaceAspect));

            Begin(wave.Surface, wave);
            _block.SetFloat(FrontId, front);
            AddSwooshes(wave);
            AddMotes(wave);
            AddRings(wave);
            AddDrops(wave, false, ref area);
            AddStars(wave, false, ref area);
            Place(wave.Surface, wave, area);
        }

        private void DrawFront(Wave wave)
        {
            Bounds area = new(Vector3.zero, Vector3.zero);

            Begin(wave.Front, wave);
            int count = AddDrops(wave, true, ref area) + AddStars(wave, true, ref area);
            wave.Front.enabled = count > 0;
            Place(wave.Front, wave, area);
        }

        private void AddSwooshes(Wave wave)
        {
            int count = 0;

            for (int i = 0; i < SwooshRadii.Length; i++)
            {
                float k = (wave.Age - .03f - i * .07f) / (.5f + .05f * i);
                if (k is <= 0 or >= 1) continue;

                int turn = i == SwooshRadii.Length - 1 ? -1 : 1;
                float head = turn * (1 - (1 - k) * (1 - k)) * 3.1f + i * 2.35f + wave.Seed;
                float length = 1.25f * Smooth(0, .25f, k) * (1 - .75f * Smooth(.55f, 1, k));

                Swooshes[count] = new Vector4(head, Mathf.Max(length, .001f), SwooshRadii[i] + .07f * k, turn);
                SwooshShapes[count] = new Vector4(.062f * (1 - .4f * Smooth(.6f, 1, k)), 1 - Smooth(.75f, 1, k));
                count++;
            }

            _block.SetVectorArray(SwooshesId, Swooshes);
            _block.SetVectorArray(SwooshShapesId, SwooshShapes);
            _block.SetFloat(SwooshCountId, count);
        }

        private void AddMotes(Wave wave)
        {
            float t = wave.Age;
            int count = 0;

            for (int i = 0; i < MoteCount; i++)
            {
                Vector2 random = wave.Motes[i];
                float end = .6f + .5f * random.y;
                float size = Mathf.Lerp(.012f, .034f, random.y * random.y) * (1 - Smooth(end - .25f, end, t));
                if (size < .002f) continue;

                float angle = i * MoteTurn + random.x;
                float distance = (.18f + .95f * Mathf.Sqrt((i + .5f) / MoteCount)) * (1 - Mathf.Exp(-10 * t)) + .1f * t;
                float twinkle = (.75f + .25f * Mathf.Sin(t * 22 + i * 2)) * Smooth(0, .03f, t);
                Motes[count++] = new Vector4(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, size, twinkle);
            }

            _block.SetVectorArray(MotesId, Motes);
            _block.SetFloat(MoteCountId, count);
        }

        private void AddRings(Wave wave)
        {
            int count = 0;

            for (int i = 0; i < DropCount; i++)
            {
                DropPath path = new(wave, i);
                float k = (wave.Age - path.Born - path.Life) / RingDuration;
                if (k is <= 0 or >= 1) continue;

                Vector2 landing = path.At(1);
                Rings[count++] = new Vector4(landing.x, landing.y, .17f * Mathf.Sqrt(k), (1 - k) * .9f);
            }

            _block.SetVectorArray(RingsId, Rings);
            _block.SetFloat(RingCountId, count);
        }

        private int AddDrops(Wave wave, bool isFront, ref Bounds area)
        {
            int count = 0;

            for (int i = 0; i < DropCount; i++)
            {
                DropPath path = new(wave, i);
                float k = (wave.Age - path.Born) / path.Life;
                if (k is <= .01f or >= 1 || path.IsFront != isFront) continue;

                Vector3 random = wave.Drops[i];
                float height = (.34f + .36f * random.z) * 4 * k * (1 - k) * Mathf.Lerp(1, .8f, path.Distance);
                Vector2 place = path.At(k) * new Vector2(1, SurfaceAspect) + Vector2.up * height;
                float size = Mathf.Lerp(.04f, .088f, random.y * random.y) * Smooth(0, .12f, k) * (1 - .35f * k);

                Drops[count++] = new Vector4(place.x, place.y, size, 1 + .45f * Mathf.Abs(1 - 2 * k));
                area.Encapsulate(new Bounds(place, Vector3.one * (Margin * 2)));
            }

            _block.SetVectorArray(DropsId, Drops);
            _block.SetFloat(DropCountId, count);
            return count;
        }

        private int AddStars(Wave wave, bool isFront, ref Bounds area)
        {
            int count = 0;

            for (int i = 0; i < StarCount; i++)
            {
                Vector3 random = wave.Stars[i];
                float angle = (i + .45f * random.x + .1f) / StarCount * Mathf.PI * 2 * ScatterStep;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                float t = wave.Age - .02f - .05f * random.z;
                if (t <= 0 || direction.y <= FrontLimit != isFront) continue;

                float end = .62f + .26f * random.y;
                // 세 개에 하나는 큰 별. 튀어나올 때 살짝 출렁이고 끝에 작아지며 사라짐
                float size = Mathf.Lerp(.06f, .145f, i % 3 == 0 ? 1 : random.y * .6f) * Smooth(0, .1f, t)
                    * (1 + .25f * Mathf.Exp(-9 * t) * Mathf.Sin(t * 30)) * (1 - Smooth(end - .16f, end, t));
                if (size < .005f) continue;

                float go = 1 - Mathf.Exp(-9 * t);
                Vector2 place = direction * new Vector2(1, StarAspect) * (.35f + (.74f + .3f * random.z) * go + .05f * t);
                place.y += .12f * Mathf.Sin(Mathf.Clamp01(t / .45f) * Mathf.PI) - .03f * t;
                float turn = (random.x - .5f) * .9f + (1 - go) * (random.y > .5f ? 2.4f : -2.4f) + .18f * Mathf.Sin(t * 6 + i);

                Stars[count++] = new Vector4(place.x, place.y, size, turn);
                area.Encapsulate(new Bounds(place, Vector3.one * (Margin * 2)));
            }

            _block.SetVectorArray(StarsId, Stars);
            _block.SetFloat(StarCountId, count);
            return count;
        }

        // 셰이더의 smoothstep과 같음
        private static float Smooth(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private void Begin(SpriteRenderer layer, Wave wave)
        {
            _block ??= new MaterialPropertyBlock();
            layer.GetPropertyBlock(_block);
            _block.SetVector(OriginId, new Vector4(wave.Point.x, wave.Point.y, wave.Radius));
            _block.SetVector(SplashId, new Vector4(wave.Age, Opacity, wave.Seed));
        }

        // area: 공명 반경 배율
        private void Place(SpriteRenderer layer, Wave wave, Bounds area)
        {
            Vector2 size = area.size * wave.Radius;

            PondArt.Place(layer, PondArt.Blank, size.x, size.y);
            layer.transform.position = wave.Point + (Vector2)area.center * wave.Radius;
            layer.SetPropertyBlock(_block);
        }

        private Wave Rent()
        {
            Wave oldest = null;
            foreach (Wave wave in _waves)
            {
                if (!wave.IsActive) return wave;
                if (oldest == null || wave.Age > oldest.Age) oldest = wave;
            }

            if (_waves.Count >= MaxWaves) return oldest;

            Wave added = new()
            {
                Surface = CreateLayer("EchoWaveSurface", SurfaceOrder, _surfaceMaterial),
                Front = CreateLayer("EchoWaveFront", FrontOrder, _frontMaterial),
            };
            _waves.Add(added);
            return added;
        }

        private SpriteRenderer CreateLayer(string label, int order, Material material)
        {
            SpriteRenderer layer = PondArt.Layer(transform, label, order);
            layer.sharedMaterial = material;
            layer.enabled = false;
            return layer;
        }

        private static bool Prepare()
        {
            SplashNoise.Prepare();
            if (_surfaceMaterial && _frontMaterial) return true;

            Shader surface = Resources.Load<Shader>(SurfaceShaderPath);
            Shader front = Resources.Load<Shader>(FrontShaderPath);
            if (!surface || !front) return false;

            _surfaceMaterial = new Material(surface);
            _frontMaterial = new Material(front);
            return true;
        }
    }
}
