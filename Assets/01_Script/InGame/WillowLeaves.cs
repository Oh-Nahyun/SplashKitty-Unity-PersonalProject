using UnityEngine;

namespace SplashKitty.InGame
{
    // 배경 오브젝트에 붙어 버드나무에서 잎이 팔랑이며 떨어져 물 위에 내려앉는 연출 (배경 px 좌표)
    public class WillowLeaves : MonoBehaviour
    {
        /// <summary>
        /// 동시에 움직이는 잎 수
        /// </summary>
        private const int LeafCount = 9;

        /// <summary>
        /// 잎 텍스처 종류 수
        /// </summary>
        private const int LeafKinds = 3;

        /// <summary>
        /// 떨어지는 동안 정렬 순서 (고양이, 물보라 위 / 버드나무 아래)
        /// </summary>
        private const int FallingOrder = 19;

        /// <summary>
        /// 물에 내려앉은 뒤 정렬 순서 (물 표현 레이어 위 수면)
        /// </summary>
        private const int FloatingOrder = 5;

        /// <summary>
        /// 잎 크기 (배경 px)
        /// </summary>
        private static readonly Vector2 LeafSize = new(32f, 10f);

        /// <summary>
        /// 잎 크기 편차 범위 (배율)
        /// </summary>
        private static readonly Vector2 ScaleRange = new(0.8f, 1.15f);

        /// <summary>
        /// 잎이 떨어지기 시작하는 버드나무 줄기 영역 (배경 중심 기준 px, 최소 x·y ~ 최대 x·y)
        /// </summary>
        private static readonly Rect SpawnArea = Rect.MinMaxRect(-800f, 150f, -160f, 380f);

        /// <summary>
        /// 떨어지는 거리 범위 (배경 px)
        /// </summary>
        private static readonly Vector2 FallDistance = new(70f, 220f);

        /// <summary>
        /// 떨어지는 속도 범위 (배경 px/초)
        /// </summary>
        private static readonly Vector2 FallSpeed = new(28f, 48f);

        /// <summary>
        /// 바람에 옆으로 밀리는 속도 (배경 px/초)
        /// </summary>
        private const float WindDrift = 12f;

        /// <summary>
        /// 좌우로 팔랑이는 폭 (배경 px)
        /// </summary>
        private const float FlutterWidth = 14f;

        /// <summary>
        /// 팔랑이는 빠르기 (rad/초)
        /// </summary>
        private const float FlutterSpeed = 2.6f;

        /// <summary>
        /// 팔랑일 때 기우는 각도 (deg)
        /// </summary>
        private const float FlutterTilt = 38f;

        /// <summary>
        /// 물 위에 떠 있는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 FloatTime = new(3f, 5f);

        /// <summary>
        /// 물 위에서 흘러가는 속도 (배경 px/초)
        /// </summary>
        private const float FloatDrift = 6f;

        /// <summary>
        /// 나타나고 사라지는 시간 (초)
        /// </summary>
        private const float FadeTime = 0.8f;

        /// <summary>
        /// 다음 잎이 떨어지기까지 기다리는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 SpawnInterval = new(0.5f, 1.6f);

        /// <summary>
        /// 잎 렌더러
        /// </summary>
        private SpriteRenderer[] _leaves;

        /// <summary>
        /// 잎 상태
        /// </summary>
        private Leaf[] _states;

        /// <summary>
        /// 다음 잎이 떨어지기까지 남은 시간 (초)
        /// </summary>
        private float _spawnTimer;

        /// <summary>
        /// 잎 하나의 움직임 상태
        /// </summary>
        private struct Leaf
        {
            public bool Active;
            public bool Landed;
            public Vector2 Position;
            public float LandY;
            public float Speed;
            public float Phase;
            public float Age;
            public float FloatLeft;
            public float Angle;
        }

        public void Build()
        {
            _leaves = new SpriteRenderer[LeafCount];
            _states = new Leaf[LeafCount];

            for (int i = 0; i < LeafCount; i++)
            {
                SpriteRenderer leaf = PondArt.Layer(transform, "WillowLeaf", FallingOrder);
                float scale = Random.Range(ScaleRange.x, ScaleRange.y);

                PondArt.Place(leaf, PondArt.Get("WillowLeaf" + (i % LeafKinds)), LeafSize.x * scale, LeafSize.y * scale);
                leaf.enabled = false;
                _leaves[i] = leaf;
            }
        }

        public void SetVisible(bool visible)
        {
            enabled = visible;
            for (int i = 0; i < LeafCount; i++)
            {
                _states[i].Active = false;
                _leaves[i].enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = Random.Range(SpawnInterval.x, SpawnInterval.y);
                TrySpawn();
            }

            for (int i = 0; i < LeafCount; i++)
            {
                if (_states[i].Active) Step(i, dt);
            }
        }

        private void TrySpawn()
        {
            for (int i = 0; i < LeafCount; i++)
            {
                if (_states[i].Active) continue;

                Vector2 start = new(Random.Range(SpawnArea.xMin, SpawnArea.xMax), Random.Range(SpawnArea.yMin, SpawnArea.yMax));
                _states[i] = new Leaf
                {
                    Active = true,
                    Position = start,
                    LandY = start.y - Random.Range(FallDistance.x, FallDistance.y),
                    Speed = Random.Range(FallSpeed.x, FallSpeed.y),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    FloatLeft = Random.Range(FloatTime.x, FloatTime.y),
                    Angle = Random.Range(0f, 360f),
                };
                _leaves[i].sortingOrder = FallingOrder;
                _leaves[i].enabled = true;
                return;
            }
        }

        private void Step(int i, float dt)
        {
            ref Leaf leaf = ref _states[i];
            SpriteRenderer renderer = _leaves[i];
            float alpha;

            leaf.Age += dt;
            if (!leaf.Landed)
            {
                // 좌우로 팔랑이며 천천히 내려옴 (옆으로 흔들릴 때 덜 떨어짐)
                float flutter = Mathf.Sin(leaf.Age * FlutterSpeed + leaf.Phase);
                leaf.Position.x += (WindDrift + flutter * FlutterWidth * FlutterSpeed * 0.5f) * dt;
                leaf.Position.y -= leaf.Speed * (0.55f + 0.45f * Mathf.Abs(Mathf.Cos(leaf.Age * FlutterSpeed + leaf.Phase))) * dt;
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, leaf.Angle + flutter * FlutterTilt);
                alpha = Mathf.Clamp01(leaf.Age / FadeTime);

                if (leaf.Position.y <= leaf.LandY)
                {
                    // 물 위에 내려앉아 수면 아래 순서로
                    leaf.Landed = true;
                    leaf.Angle += flutter * FlutterTilt;
                    renderer.sortingOrder = FloatingOrder;
                }
            }
            else
            {
                leaf.FloatLeft -= dt;
                leaf.Position.x += FloatDrift * dt;
                leaf.Angle += Mathf.Sin(leaf.Age * 0.8f + leaf.Phase) * 6f * dt;
                renderer.transform.localRotation = Quaternion.Euler(0f, 0f, leaf.Angle);
                alpha = Mathf.Clamp01(leaf.FloatLeft / FadeTime);

                if (leaf.FloatLeft <= 0f)
                {
                    leaf.Active = false;
                    renderer.enabled = false;
                    return;
                }
            }

            renderer.transform.localPosition = leaf.Position;
            renderer.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
