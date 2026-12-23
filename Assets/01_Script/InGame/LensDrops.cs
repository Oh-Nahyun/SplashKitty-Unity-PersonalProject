using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 고양이가 고개를 털 때 카메라에 튀어 맺혔다가 마르는 물방울 몇 개. 물방울이 없으면 꺼져 있어 비용이 들지 않음
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class LensDrops : MonoBehaviour
    {
        /// <summary>
        /// 효과 셰이더 리소스 경로 (등장 연출과 물방울 질감을 함께 씀)
        /// </summary>
        private const string ShaderPath = "Pond/Surfacing";

        /// <summary>
        /// 맺힌 물방울 패스 번호
        /// </summary>
        private const int DropsPass = 2;

        /// <summary>
        /// 셰이더가 그릴 수 있는 최대 물방울 수
        /// </summary>
        private const int MaxDrops = 12;

        /// <summary>
        /// 한 번에 튀는 큰 물방울 수
        /// </summary>
        private const int LargeCount = 6;

        /// <summary>
        /// 한 번에 튀는 잔 물방울 수
        /// </summary>
        private const int SmallCount = 5;

        /// <summary>
        /// 물방울이 차례로 튀는 시간 (초). 고개를 터는 시간 안에 끝나야 함
        /// </summary>
        private const float SpawnTime = .26f;

        /// <summary>
        /// 화면에 부딪혀 퍼지는 시간 (초)
        /// </summary>
        private const float HitTime = .14f;

        /// <summary>
        /// 튄 방향으로 늘어난 모양이 둥글어지는 시간 (초)
        /// </summary>
        private const float RoundTime = .35f;

        /// <summary>
        /// 부딪힌 순간 늘어난 정도
        /// </summary>
        private const float HitStretch = .7f;

        /// <summary>
        /// 수명 중 마르기 시작하는 비율
        /// </summary>
        private const float DryStart = .6f;

        /// <summary>
        /// 자리를 다시 고르는 최대 횟수
        /// </summary>
        private const int PlaceTries = 24;

        /// <summary>
        /// 화면 좌우 끝에서 비워 두는 폭 (화면 높이 기준)
        /// </summary>
        private const float SideMargin = .06f;

        /// <summary>
        /// 큰 물방울 반지름 범위 (화면 높이 기준)
        /// </summary>
        private static readonly Vector2 LargeRadius = new(.018f, .034f);

        /// <summary>
        /// 잔 물방울 반지름 범위 (화면 높이 기준)
        /// </summary>
        private static readonly Vector2 SmallRadius = new(.005f, .011f);

        /// <summary>
        /// 고양이에서 물방울까지 거리 범위 (화면 높이 기준)
        /// </summary>
        private static readonly Vector2 Distance = new(.17f, .6f);

        /// <summary>
        /// 물방울이 맺히는 높이 범위. 위아래 UI에 가리는 곳은 피함 (화면 아래 0, 위 1)
        /// </summary>
        private static readonly Vector2 HeightRange = new(.26f, .84f);

        /// <summary>
        /// 물방울 하나가 남아 있는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 LifeRange = new(1.9f, 3.2f);

        /// <summary>
        /// 큰 물방울이 흘러내리는 거리 범위 (화면 높이 기준)
        /// </summary>
        private static readonly Vector2 SlideRange = new(.01f, .09f);

        private static readonly int DropsId = Shader.PropertyToID("_Drops");
        private static readonly int ShapesId = Shader.PropertyToID("_DropShapes");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");

        /// <summary>
        /// 맺힌 물방울 목록
        /// </summary>
        private readonly List<Drop> _drops = new(MaxDrops);

        /// <summary>
        /// 셰이더로 넘기는 중심(xy), 반지름(z), 모양 씨앗(w)
        /// </summary>
        private readonly Vector4[] _dropData = new Vector4[MaxDrops];

        /// <summary>
        /// 셰이더로 넘기는 튄 방향(xy), 늘어난 정도(z), 물길 길이(w)
        /// </summary>
        private readonly Vector4[] _shapeData = new Vector4[MaxDrops];

        /// <summary>
        /// 물방울이 맺히는 카메라
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// 효과 머티리얼
        /// </summary>
        private Material _material;

        /// <summary>
        /// 물방울이 튀기 시작한 뒤 지난 시간 (초)
        /// </summary>
        private float _time;

        private readonly struct Drop
        {
            /// <summary>
            /// 맺힌 자리 (x는 화면비를 곱한 값)
            /// </summary>
            public readonly Vector2 Position;

            /// <summary>
            /// 고양이에서 튀어 온 방향
            /// </summary>
            public readonly Vector2 Direction;

            /// <summary>
            /// 다 퍼졌을 때 반지름
            /// </summary>
            public readonly float Radius;

            /// <summary>
            /// 튀는 시각 (초)
            /// </summary>
            public readonly float Birth;

            /// <summary>
            /// 남아 있는 시간 (초)
            /// </summary>
            public readonly float Life;

            /// <summary>
            /// 흘러내리는 거리
            /// </summary>
            public readonly float Slide;

            /// <summary>
            /// 울퉁불퉁한 모양을 정하는 값
            /// </summary>
            public readonly float Seed;

            public Drop(Vector2 position, Vector2 direction, float radius, float birth, float slide)
            {
                Position = position;
                Direction = direction;
                Radius = radius;
                Birth = birth;
                Slide = slide;
                Life = Pick(LifeRange);
                Seed = Random.value * 2f * Mathf.PI;
            }
        }

        /// <summary>
        /// 카메라에 효과를 붙임 (셰이더를 쓸 수 없으면 null)
        /// </summary>
        public static LensDrops Attach(Camera targetCamera)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null || !shader.isSupported) return null;

            LensDrops drops = targetCamera.gameObject.AddComponent<LensDrops>();
            drops._camera = targetCamera;
            drops._material = new Material(shader);
            drops.enabled = false;
            return drops;
        }

        /// <summary>
        /// 월드 좌표에서 사방으로 튄 물방울을 화면에 맺히게 함
        /// </summary>
        public void Splash(Vector2 source)
        {
            Vector2 center = _camera.WorldToViewportPoint(source);

            center.x *= _camera.aspect;
            _drops.Clear();
            _time = 0f;
            for (int i = 0; i < LargeCount + SmallCount; i++) TryAddDrop(center, i < LargeCount);

            enabled = true;
        }

        // 화면 밖이거나 다른 물방울과 겹치면 자리를 다시 고르고, 끝내 없으면 그 방울은 건너뜀
        private void TryAddDrop(Vector2 center, bool isLarge)
        {
            float radius = Pick(isLarge ? LargeRadius : SmallRadius);

            for (int i = 0; i < PlaceTries; i++)
            {
                float angle = Random.value * 2f * Mathf.PI;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 position = center + direction * Pick(Distance);

                if (!IsFree(position, radius)) continue;

                _drops.Add(new Drop(position, direction, radius, Random.value * SpawnTime, isLarge ? Pick(SlideRange) : 0f));
                return;
            }
        }

        private bool IsFree(Vector2 position, float radius)
        {
            if (position.x < SideMargin || position.x > _camera.aspect - SideMargin) return false;
            if (position.y < HeightRange.x || position.y > HeightRange.y) return false;

            foreach (Drop drop in _drops)
            {
                if ((drop.Position - position).magnitude < (drop.Radius + radius) * 1.6f) return false;
            }

            return true;
        }

        private static float Pick(Vector2 range) => Mathf.Lerp(range.x, range.y, Random.value);

        private void Update()
        {
            bool isWet = false;

            _time += Time.deltaTime;
            for (int i = 0; i < MaxDrops; i++)
            {
                _dropData[i] = _shapeData[i] = Vector4.zero;
                if (i >= _drops.Count) continue;

                float age = _time - _drops[i].Birth;

                isWet |= age < _drops[i].Life;
                if (age > 0f && age < _drops[i].Life) WriteDrop(i, _drops[i], age);
            }

            if (!isWet) enabled = false;
        }

        private void WriteDrop(int index, Drop drop, float age)
        {
            float hit = Mathf.Clamp01(age / HitTime);
            float dry = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DryStart, 1f, age / drop.Life));
            // 부딪히며 살짝 크게 퍼졌다가 제 크기로 돌아옴
            float spread = hit * (1f + .5f * Mathf.Sin(hit * Mathf.PI));
            float slide = drop.Slide * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoundTime, drop.Life, age));
            float stretch = HitStretch * (1f - Mathf.SmoothStep(0f, 1f, age / RoundTime));

            _dropData[index] = new Vector4(drop.Position.x, drop.Position.y - slide, drop.Radius * spread * (1f - dry), drop.Seed);
            _shapeData[index] = new Vector4(drop.Direction.x, drop.Direction.y, stretch, slide * (1f - dry));
        }

        private void OnDestroy()
        {
            if (_material) Destroy(_material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            _material.SetVectorArray(DropsId, _dropData);
            _material.SetVectorArray(ShapesId, _shapeData);
            _material.SetFloat(AspectId, (float)source.width / source.height);
            Graphics.Blit(source, destination, _material, DropsPass);
        }
    }
}
