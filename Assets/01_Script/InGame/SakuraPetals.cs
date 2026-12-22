using UnityEngine;

namespace SplashKitty.InGame
{
    // 배경 오브젝트에 붙어 배경 px 좌표로 움직이는 벚꽃잎 연출
    public class SakuraPetals : MonoBehaviour
    {
        /// <summary>
        /// 동시에 떠다니는 꽃잎 수
        /// </summary>
        private const int PetalCount = 30;

        /// <summary>
        /// 꽃잎 텍스처 종류 수
        /// </summary>
        private const int PetalKinds = 3;

        /// <summary>
        /// 꽃잎 정렬 순서 (물 표현 레이어 위 수면)
        /// </summary>
        private const int PetalOrder = 5;

        /// <summary>
        /// 꽃잎이 보이는 배경 절반 크기 (배경 px)
        /// </summary>
        private static readonly Vector2 HalfArea = new(836f, 470f);

        /// <summary>
        /// 화면 밖에서 생겨 들어오는 여유 거리 (배경 px)
        /// </summary>
        private const float SpawnMargin = 30f;

        /// <summary>
        /// 물살 기본 방향 (왼쪽 위에서 오른쪽 아래로)
        /// </summary>
        private static readonly Vector2 FlowDirection = new Vector2(1f, -0.32f).normalized;

        /// <summary>
        /// 꽃잎 흐름 속도 범위 (배경 px/초)
        /// </summary>
        private static readonly Vector2 SpeedRange = new(18f, 38f);

        /// <summary>
        /// 꽃잎 크기 범위 (배경 px)
        /// </summary>
        private static readonly Vector2 SizeRange = new(15f, 24f);

        /// <summary>
        /// 물살 방향 흔들림 범위 (rad)
        /// </summary>
        private const float FlowSpread = 0.45f;

        /// <summary>
        /// 좌우로 살랑이는 폭 (배경 px/초)
        /// </summary>
        private const float SwayAmount = 9f;

        /// <summary>
        /// 꽃잎이 나타나고 사라지는 시간 (초)
        /// </summary>
        private const float FadeTime = 1.2f;

        /// <summary>
        /// 꽃잎 하나가 떠 있는 시간 범위 (초)
        /// </summary>
        private static readonly Vector2 LifeRange = new(14f, 24f);

        /// <summary>
        /// 꽃잎 최대 불투명도
        /// </summary>
        private const float PetalAlpha = 0.95f;

        /// <summary>
        /// 꽃잎 렌더러
        /// </summary>
        private SpriteRenderer[] _petals;

        /// <summary>
        /// 꽃잎 위치 (배경 px)
        /// </summary>
        private Vector2[] _positions;

        /// <summary>
        /// 꽃잎 이동 속도 (배경 px/초)
        /// </summary>
        private Vector2[] _velocities;

        /// <summary>
        /// 꽃잎 회전 각도 (deg)
        /// </summary>
        private float[] _angles;

        /// <summary>
        /// 꽃잎 회전 속도 (deg/초)
        /// </summary>
        private float[] _spins;

        /// <summary>
        /// 꽃잎 나이 (초)
        /// </summary>
        private float[] _ages;

        /// <summary>
        /// 꽃잎 수명 (초)
        /// </summary>
        private float[] _lives;

        /// <summary>
        /// 꽃잎마다 다른 살랑임 위상
        /// </summary>
        private float[] _phases;

        public void Build()
        {
            _petals = new SpriteRenderer[PetalCount];
            _positions = new Vector2[PetalCount];
            _velocities = new Vector2[PetalCount];
            _angles = new float[PetalCount];
            _spins = new float[PetalCount];
            _ages = new float[PetalCount];
            _lives = new float[PetalCount];
            _phases = new float[PetalCount];

            for (int i = 0; i < PetalCount; i++)
            {
                SpriteRenderer petal = PondArt.Layer(transform, "SakuraPetal", PetalOrder);
                Sprite sprite = PondArt.Get("SakuraPetal" + (i % PetalKinds));
                float size = Random.Range(SizeRange.x, SizeRange.y);

                PondArt.Place(petal, sprite, size, size);
                _petals[i] = petal;
                Respawn(i, true);
            }
        }

        public void SetVisible(bool visible)
        {
            enabled = visible;
            foreach (SpriteRenderer petal in _petals)
            {
                petal.enabled = visible;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            for (int i = 0; i < PetalCount; i++)
            {
                _ages[i] += dt;
                Vector2 side = new(-_velocities[i].y, _velocities[i].x);
                float sway = Mathf.Sin(_ages[i] * 1.3f + _phases[i]) * SwayAmount;

                _positions[i] += (_velocities[i] + side.normalized * sway) * dt;
                _angles[i] += _spins[i] * dt;

                if (_ages[i] > _lives[i] || IsOutside(_positions[i]))
                {
                    Respawn(i, false);
                }

                float fadeIn = Mathf.Clamp01(_ages[i] / FadeTime);
                float fadeOut = Mathf.Clamp01((_lives[i] - _ages[i]) / FadeTime);
                SpriteRenderer petal = _petals[i];

                petal.transform.localPosition = _positions[i];
                petal.transform.localRotation = Quaternion.Euler(0f, 0f, _angles[i]);
                petal.color = new Color(1f, 1f, 1f, PetalAlpha * Mathf.Min(fadeIn, fadeOut));
            }
        }

        private static bool IsOutside(Vector2 position)
        {
            return Mathf.Abs(position.x) > HalfArea.x + SpawnMargin * 2f
                || Mathf.Abs(position.y) > HalfArea.y + SpawnMargin * 2f;
        }

        // 처음에는 화면 곳곳에, 이후에는 물살 위쪽 가장자리나 연못 어딘가에 내려앉듯 생김
        private void Respawn(int index, bool scatter)
        {
            Vector2 position;

            if (scatter || Random.value < 0.4f)
            {
                position = new Vector2(Random.Range(-HalfArea.x, HalfArea.x), Random.Range(-HalfArea.y, HalfArea.y));
            }
            else if (Random.value < 0.6f)
            {
                position = new Vector2(-HalfArea.x - SpawnMargin, Random.Range(-HalfArea.y, HalfArea.y));
            }
            else
            {
                position = new Vector2(Random.Range(-HalfArea.x, HalfArea.x * 0.5f), HalfArea.y + SpawnMargin);
            }

            float turn = Random.Range(-FlowSpread, FlowSpread);
            Vector2 direction = new(
                FlowDirection.x * Mathf.Cos(turn) - FlowDirection.y * Mathf.Sin(turn),
                FlowDirection.x * Mathf.Sin(turn) + FlowDirection.y * Mathf.Cos(turn));

            _positions[index] = position;
            _velocities[index] = direction * Random.Range(SpeedRange.x, SpeedRange.y);
            _angles[index] = Random.Range(0f, 360f);
            _spins[index] = Random.Range(-40f, 40f);
            _phases[index] = Random.Range(0f, Mathf.PI * 2f);
            _ages[index] = scatter ? Random.Range(FadeTime, LifeRange.x) : 0f;
            _lives[index] = Random.Range(LifeRange.x, LifeRange.y);
        }
    }
}
