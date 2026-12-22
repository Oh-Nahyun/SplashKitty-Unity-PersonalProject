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
        /// 물가에서 뻗어 나온 벚나무 가지의 물그림자 위치 (배경 px)
        /// </summary>
        private static readonly Vector3 SakuraShadowOffset = new(-40f, -120f, 0f);

        /// <summary>
        /// 벚나무 가지 물그림자 색 (맑은 물에 옅게 비침)
        /// </summary>
        private static readonly Color SakuraShadowColor = new(0.02f, 0.28f, 0.3f, 0.42f);

        /// <summary>
        /// 벚꽃 개울 연못 꾸밈 이름
        /// </summary>
        public const string SakuraStyle = "sakura";

        /// <summary>
        /// 안개 호수 연못 꾸밈 이름
        /// </summary>
        public const string MistStyle = "mist";

        /// <summary>
        /// 안개 호수의 왼쪽 위 물가에서 늘어진 버드나무 텍스처 이름과 배경 중심 기준 위치 (배경 px)
        /// 물고기를 잡는 연못 타원 바깥에 있고, 줄기 끝만 안쪽으로 살짝 걸침
        /// </summary>
        private static readonly (string Name, Vector2 Center)[] MistLayout =
        {
            ("MistWillow", new Vector2(-449.5f, 236.5f)),
        };

        /// <summary>
        /// 버드나무 물그림자 위치 (배경 px)
        /// </summary>
        private static readonly Vector3 MistShadowOffset = new(36f, -90f, 0f);

        /// <summary>
        /// 버드나무 물그림자 색 (안개 낀 물에 옅게 비침)
        /// </summary>
        private static readonly Color MistShadowColor = new(0.12f, 0.16f, 0.3f, 0.34f);

        /// <summary>
        /// 벚나무 흔들림 (오른쪽 화면 밖 줄기 쪽은 그대로, 왼쪽 가지 끝으로 갈수록 위아래로 크게)
        /// </summary>
        private static readonly SwayArt.Settings SakuraSway = new()
        {
            VerticalAnchor = true,
            Anchor = 1f,
            Reach = 1f,
            Amplitude = 0.031f,
            Speed = 0.9f,
            Wave = 2.5f,
        };

        /// <summary>
        /// 버드나무 흔들림 (위쪽 가지는 그대로, 늘어진 줄기 끝으로 갈수록 크게)
        /// </summary>
        private static readonly SwayArt.Settings WillowSway = new()
        {
            Anchor = 1f,
            Reach = 1f,
            Amplitude = 0.018f,
            Speed = 0.9f,
            Wave = 4f,
        };

        /// <summary>
        /// 기본 연못의 연잎, 연꽃 텍스처 이름과 배경 중심 기준 위치 (배경 px)
        /// </summary>
        private static readonly (string Name, Vector2 Center)[] LotusLayout =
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
        /// 벚꽃 개울의 오른쪽 위 물가에서 뻗어 나온 벚나무 가지 텍스처 이름과 배경 중심 기준 위치 (배경 px)
        /// 물고기를 잡는 연못 타원 바깥을 따라 뻗고, 꽃 몇 송이만 안쪽으로 살짝 걸침
        /// </summary>
        private static readonly (string Name, Vector2 Center)[] SakuraLayout =
        {
            ("SakuraTree", new Vector2(396.5f, 272f)),
        };

        /// <summary>
        /// 물가 나무 정렬 순서 (고양이, 튀어 오른 물고기, 물보라보다 위 맨 앞)
        /// </summary>
        private const int ShoreTreeOrder = 20;

        /// <summary>
        /// 물가 나무 전용 흐릿한 물그림자 텍스처 이름 뒤에 붙는 말
        /// </summary>
        private const string ShoreShadowSuffix = "Shadow";

        /// <summary>
        /// 지금 쓰는 장식 배치
        /// </summary>
        private (string Name, Vector2 Center)[] _layout = LotusLayout;

        /// <summary>
        /// 떠다니는 장식 렌더러
        /// </summary>
        private SpriteRenderer[] _pieces;

        /// <summary>
        /// 장식 아래 물그림자 렌더러
        /// </summary>
        private SpriteRenderer[] _shadows;

        /// <summary>
        /// 장식에 입히는 지역 색
        /// </summary>
        private Color _tint = Color.white;

        /// <summary>
        /// 지금 쓰는 물그림자 위치
        /// </summary>
        private Vector3 _shadowOffset = ShadowOffset;

        /// <summary>
        /// 장식이 물결에 흔들리는지 (물가에 뿌리내린 나무는 물결 대신 바람에만 흔들림)
        /// </summary>
        private bool _drifts = true;

        private void Update()
        {
            if (_pieces == null || !_drifts) return;

            float time = Time.time;

            for (int i = 0; i < _pieces.Length; i++)
            {
                float phase = i * PhaseStep;
                float frequency = BaseFrequency * (1f + FrequencySpread * Mathf.Sin(phase));
                float wave = time * frequency * Mathf.PI * 2f + phase;
                Vector3 drift = new(Mathf.Sin(wave * DriftXRatio) * DriftX, Mathf.Sin(wave) * DriftY, 0f);
                Transform piece = _pieces[i].transform;

                piece.localPosition = (Vector3)_layout[i].Center + drift;
                piece.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wave * TiltRatio + phase) * TiltDegrees);
                piece.localScale = Vector3.one * (1f + Mathf.Sin(wave) * BreathScale);

                // 그림자도 장식을 따라 흔들림
                Transform shadow = _shadows[i].transform;
                shadow.localPosition = piece.localPosition + _shadowOffset;
                shadow.localRotation = piece.localRotation;
                shadow.localScale = piece.localScale;
            }
        }

        public void Build(string style)
        {
            Clear();
            bool sakura = style == SakuraStyle;
            bool mist = style == MistStyle;
            // 벚꽃 개울, 안개 호수는 물 위에 뜬 연잎 대신 물가 나무 한 그루
            bool shoreTree = sakura || mist;
            _layout = sakura ? SakuraLayout : mist ? MistLayout : LotusLayout;
            _shadowOffset = sakura ? SakuraShadowOffset : mist ? MistShadowOffset : ShadowOffset;
            _drifts = !shoreTree;
            Color shadowColor = sakura ? SakuraShadowColor : mist ? MistShadowColor : ShadowColor;
            _pieces = new SpriteRenderer[_layout.Length];
            _shadows = new SpriteRenderer[_layout.Length];

            for (int i = 0; i < _layout.Length; i++)
            {
                Sprite sprite = PondArt.Get(_layout[i].Name);
                SpriteRenderer shadow = PondArt.Layer(transform, _layout[i].Name + "Shadow", ShadowOrder);
                SpriteRenderer piece = PondArt.Layer(transform, _layout[i].Name, shoreTree ? ShoreTreeOrder : DecorOrder);

                // 물가 나무는 가장자리가 흐릿한 전용 그림자를 씀
                shadow.sprite = shoreTree ? PondArt.Get(_layout[i].Name + ShoreShadowSuffix) : sprite;
                shadow.color = shadowColor;
                shadow.transform.localPosition = (Vector3)_layout[i].Center + _shadowOffset;
                piece.sprite = sprite;
                piece.transform.localPosition = _layout[i].Center;
                piece.color = _tint;
                // 물가 나무는 제자리에서 가지, 줄기만 바람에 흔들리고, 그림자도 같이 흔들림
                if (shoreTree)
                {
                    SwayArt.Settings sway = sakura ? SakuraSway : WillowSway;
                    SwayArt.Apply(piece, sway);
                    SwayArt.Apply(shadow, sway);
                }
                _pieces[i] = piece;
                _shadows[i] = shadow;
            }
        }

        private void Clear()
        {
            if (_pieces == null) return;

            for (int i = 0; i < _pieces.Length; i++)
            {
                Destroy(_pieces[i].gameObject);
                Destroy(_shadows[i].gameObject);
            }
            _pieces = null;
            _shadows = null;
        }

        public void SetTint(Color tint)
        {
            _tint = tint;
            foreach (SpriteRenderer piece in _pieces)
            {
                piece.color = tint;
            }
        }
    }
}
