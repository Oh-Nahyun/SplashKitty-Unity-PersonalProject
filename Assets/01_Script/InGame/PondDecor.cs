using UnityEngine;

namespace SplashKitty.InGame
{
    public class PondDecor : MonoBehaviour
    {
        /// <summary>
        /// 연잎, 연꽃 장식 정렬 순서 (물 표현 레이어 위에 떠 있음)
        /// </summary>
        private const int DecorOrder = 6;

        /// <summary>
        /// 장식 아래 물그림자 정렬 순서 (물 표현 레이어 위, 장식 아래)
        /// </summary>
        private const int ShadowOrder = 5;

        /// <summary>
        /// 좌우 흔들림 폭 (배경 px)
        /// </summary>
        private const float DriftX = 3.75f;

        /// <summary>
        /// 위아래 흔들림 폭 (배경 px)
        /// </summary>
        private const float DriftY = 5f;

        /// <summary>
        /// 좌우 흔들림 빈도의 위아래 흔들림 대비 비율
        /// </summary>
        private const float DriftXRatio = 0.7f;

        /// <summary>
        /// 기울기 흔들림 폭 (deg)
        /// </summary>
        private const float TiltDegrees = 0.8f;

        /// <summary>
        /// 기울기 흔들림 빈도의 위아래 흔들림 대비 비율
        /// </summary>
        private const float TiltRatio = 0.5f;

        /// <summary>
        /// 물결에 들렸다 가라앉을 때 커졌다 작아지는 비율
        /// </summary>
        private const float BreathScale = 0.0085f;

        /// <summary>
        /// 위아래 흔들림 기본 빈도 (Hz)
        /// </summary>
        private const float BaseFrequency = 0.18f;

        /// <summary>
        /// 장식마다 엇갈리는 위상 간격 (rad)
        /// </summary>
        private const float PhaseStep = 1.7f;

        /// <summary>
        /// 장식마다 다른 빈도 편차 비율
        /// </summary>
        private const float FrequencySpread = 0.25f;

        /// <summary>
        /// 물그림자 색
        /// </summary>
        private static readonly Color ShadowColor = new(0.02f, 0.22f, 0.24f, 0.35f);

        /// <summary>
        /// 장식 기준 물그림자 위치 (배경 px)
        /// </summary>
        private static readonly Vector3 ShadowOffset = new(6f, -9f, 0f);

        /// <summary>
        /// 장식 텍스처 이름과 배경 중심 기준 위치 (배경 px)
        /// </summary>
        private static readonly (string Name, Vector2 Center)[] Layout =
        {
            ("PondDecor00", new Vector2(-707f, 363f)),
            ("PondDecor01", new Vector2(-633f, 317.5f)),
            ("PondDecor02", new Vector2(457f, 475f)),
            ("PondDecor03", new Vector2(698f, 401f)),
            ("PondDecor04", new Vector2(804f, 87.5f)),
            ("PondDecor05", new Vector2(-815f, -201f)),
            ("PondDecor06", new Vector2(-812.5f, -277.5f)),
            ("PondDecor07", new Vector2(-697f, -410f)),
            ("PondDecor08", new Vector2(-446f, -429f)),
            ("PondDecor09", new Vector2(484.5f, -431.5f)),
            ("PondDecor10", new Vector2(719f, -362f)),
            ("PondDecor11", new Vector2(817f, -179.5f)),
        };

        /// <summary>
        /// 떠다니는 장식 렌더러
        /// </summary>
        private SpriteRenderer[] _pieces;

        private void Update()
        {
            if (_pieces == null) return;

            float time = Time.time;

            for (int i = 0; i < _pieces.Length; i++)
            {
                float phase = i * PhaseStep;
                float frequency = BaseFrequency * (1f + FrequencySpread * Mathf.Sin(phase));
                float wave = time * frequency * Mathf.PI * 2f + phase;
                Vector3 drift = new(Mathf.Sin(wave * DriftXRatio) * DriftX, Mathf.Sin(wave) * DriftY, 0f);
                Transform piece = _pieces[i].transform;

                piece.localPosition = (Vector3)Layout[i].Center + drift;
                piece.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wave * TiltRatio + phase) * TiltDegrees);
                piece.localScale = Vector3.one * (1f + Mathf.Sin(wave) * BreathScale);
            }
        }

        public void Build()
        {
            _pieces = new SpriteRenderer[Layout.Length];

            for (int i = 0; i < Layout.Length; i++)
            {
                Sprite sprite = PondArt.Get(Layout[i].Name);
                SpriteRenderer shadow = PondArt.Layer(transform, Layout[i].Name + "Shadow", ShadowOrder);
                SpriteRenderer piece = PondArt.Layer(transform, Layout[i].Name, DecorOrder);

                shadow.sprite = sprite;
                shadow.color = ShadowColor;
                shadow.transform.localPosition = (Vector3)Layout[i].Center + ShadowOffset;
                piece.sprite = sprite;
                piece.transform.localPosition = Layout[i].Center;
                _pieces[i] = piece;
            }
        }

        public void SetTint(Color tint)
        {
            foreach (SpriteRenderer piece in _pieces)
            {
                piece.color = tint;
            }
        }
    }
}
