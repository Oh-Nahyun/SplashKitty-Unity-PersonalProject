using System;
using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 물속에서 고개를 들고 나와 연못을 바라보는 등장 연출 (카메라를 플레이어의 눈으로 취급)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SurfacingIntro : MonoBehaviour
    {
        /// <summary>
        /// 화면을 덮은 물막이 흘러내리기 시작하는 시각 (초)
        /// </summary>
        private const float DrainStart = 1.75f;

        /// <summary>
        /// 물막이 다 흘러내리는 시각 (초)
        /// </summary>
        private const float DrainEnd = 3.1f;

        /// <summary>
        /// HUD가 나타나고 조작이 풀리는 시각 (초)
        /// </summary>
        private const float RevealStart = 3.1f;

        /// <summary>
        /// HUD가 다 나타나는 시각 (초)
        /// </summary>
        private const float RevealEnd = 3.7f;

        /// <summary>
        /// 물방울이 마르기 시작하는 시각 (초)
        /// </summary>
        private const float DryStart = 2.9f;

        /// <summary>
        /// 물방울이 다 말라 연출이 끝나는 시각 (초)
        /// </summary>
        private const float Duration = 6f;

        /// <summary>
        /// 물 색이 지금 지역 물빛으로 바뀌는 시간 (초)
        /// </summary>
        private const float ColorBlendTime = 1.2f;

        /// <summary>
        /// 클릭으로 건너뛸 때 빨리 감는 배율
        /// </summary>
        public const float SkipSpeed = 5f;

        /// <summary>
        /// 연출을 시작할 때 누른 클릭을 건너뛰기로 읽지 않는 시간 (초)
        /// </summary>
        public const float SkipGuard = .35f;

        /// <summary>
        /// 로딩으로 프레임이 끊겨도 연출이 건너뛰지 않게 하는 한 프레임 최대 시간 (초)
        /// </summary>
        private const float MaxDeltaTime = 1f / 30f;

        /// <summary>
        /// 수면선 높이 (화면 아래 0, 위 1). 수면에서 한 번 출렁인 뒤 화면 아래로 빠짐
        /// </summary>
        private static readonly AnimationCurve LineCurve = WaterLens.Smooth((0, 1.6f), (1.35f, 1.12f), (1.8f, .5f), (2.08f, .64f), (2.6f, -.2f));

        /// <summary>
        /// 시선 높이 (1: 아래를 봄, 0: 정면). 고개를 들다 살짝 지나친 뒤 돌아옴
        /// </summary>
        private static readonly AnimationCurve PitchCurve = WaterLens.Smooth((0, 1), (1.2f, .7f), (2.4f, -.75f), (3.3f, 0));

        /// <summary>
        /// 화면 확대 정도 (1: 물속, 0: 평소)
        /// </summary>
        private static readonly AnimationCurve ZoomCurve = WaterLens.Smooth((0, 1), (1.4f, .85f), (3.5f, 0));

        /// <summary>
        /// 물이 탁해 연못이 가려지는 정도
        /// </summary>
        private static readonly AnimationCurve MurkCurve = WaterLens.Smooth((0, 1), (.3f, .95f), (1.6f, .3f));

        /// <summary>
        /// 물 밖에서 초점이 흐린 정도
        /// </summary>
        private static readonly AnimationCurve FocusCurve = WaterLens.Smooth((2, .9f), (3.5f, 0));

        /// <summary>
        /// 물에 잠긴 채 씬을 넘어갈 때 이어 줄 물 색 (잠기지 않았으면 null)
        /// </summary>
        private static Color? _carriedColor;

        /// <summary>
        /// 앞 씬에서 연출을 건너뛰었는지 여부
        /// </summary>
        private static bool _isCarriedSkip;

        /// <summary>
        /// 물속 화면
        /// </summary>
        private WaterLens _lens;

        /// <summary>
        /// 타이틀이나 이전 연못에서 이어지는 처음 물 색
        /// </summary>
        private Color _startColor;

        /// <summary>
        /// 지금 지역의 물 색
        /// </summary>
        private Color _waterColor;

        /// <summary>
        /// HUD 등장 비율을 전달할 함수 (0~1)
        /// </summary>
        private Action<float> _reveal;

        /// <summary>
        /// 조작을 풀 때 부를 함수
        /// </summary>
        private Action _unlock;

        /// <summary>
        /// 연출 진행 시각 (초)
        /// </summary>
        private float _time;

        /// <summary>
        /// 씬이 열린 뒤 지난 시간 (초)
        /// </summary>
        private float _elapsed;

        /// <summary>
        /// 씬 준비가 끝나 떠오르기 시작했는지 여부
        /// </summary>
        private bool _isRising;

        /// <summary>
        /// 건너뛰는 중인지 여부
        /// </summary>
        private bool _isSkipping;

        /// <summary>
        /// 조작이 풀렸는지 여부
        /// </summary>
        private bool _isUnlocked;

        /// <summary>
        /// 카메라를 바로 물속 화면으로 덮음 (셰이더를 쓸 수 없으면 null)
        /// </summary>
        public static SurfacingIntro Begin(Camera targetCamera) => Begin(WaterLens.Attach(targetCamera), false);

        /// <summary>
        /// 풍덩 빠진 물속 화면을 그대로 이어받음 (물속 화면이 없으면 null)
        /// </summary>
        public static SurfacingIntro Begin(WaterLens lens, bool isSkipping)
        {
            if (lens == null) return null;

            SurfacingIntro intro = lens.gameObject.AddComponent<SurfacingIntro>();
            intro._lens = lens;
            intro._isSkipping = isSkipping;
            intro._startColor = intro._waterColor = lens.WaterColor;
            intro.ApplyLens();
            return intro;
        }

        /// <summary>
        /// 다음 씬이 물속에서 시작하도록 물 색과 건너뛰기를 남김
        /// </summary>
        public static void CarryToNextScene(Color waterColor, bool isSkipping)
        {
            _carriedColor = waterColor;
            _isCarriedSkip = isSkipping;
        }

        /// <summary>
        /// 앞 씬에서 물에 잠긴 채 넘어왔을 때만 물속 화면으로 덮음 (아니면 null)
        /// </summary>
        public static SurfacingIntro BeginIfCarried(Camera targetCamera)
        {
            if (_carriedColor is not { } waterColor) return null;

            WaterLens lens = WaterLens.Attach(targetCamera);

            _carriedColor = null;
            if (lens != null) lens.WaterColor = waterColor;
            return Begin(lens, _isCarriedSkip);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _carriedColor = null;

        /// <summary>
        /// 연못이 준비된 뒤 물 밖으로 떠오르기 시작
        /// </summary>
        public void Rise(Color waterColor, Action<float> reveal, Action unlock)
        {
            _waterColor = waterColor;
            _reveal = reveal;
            _unlock = unlock;
            _isRising = true;
            _reveal(0);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);

            _elapsed += dt;
            if (!_isRising) return;

            if (!_isUnlocked && _elapsed > SkipGuard && Input.anyKeyDown)
            {
                _isSkipping = true;
                TransitionSound.FadeOut();
            }

            _time += _isSkipping && !_isUnlocked ? dt * SkipSpeed : dt;

            if (_time >= RevealStart && _time - dt * SkipSpeed < RevealEnd)
            {
                _reveal(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RevealStart, RevealEnd, _time)));
            }

            ApplyLens();
            if (_time >= Duration) Destroy(this);
        }

        // 건너뛰려고 누른 클릭이 같은 프레임에 찰박으로 이어지지 않도록 모든 Update 뒤에 조작을 풂
        private void LateUpdate()
        {
            if (_isUnlocked || _time < RevealStart) return;

            _isUnlocked = true;
            _unlock();
        }

        private void OnDestroy()
        {
            if (_lens) Destroy(_lens);
        }

        private void ApplyLens()
        {
            _lens.WaterColor = Color.Lerp(_startColor, _waterColor, _time / ColorBlendTime);
            _lens.Line = LineCurve.Evaluate(_time);
            _lens.Drain = Mathf.Lerp(1.1f, WaterLens.Drained, Mathf.InverseLerp(DrainStart, DrainEnd, _time));
            _lens.Wet = 1 - Mathf.InverseLerp(DryStart, Duration, _time);
            _lens.Murk = MurkCurve.Evaluate(_time);
            _lens.Focus = FocusCurve.Evaluate(_time);
            _lens.Pitch = PitchCurve.Evaluate(_time);
            _lens.Zoom = ZoomCurve.Evaluate(_time);
        }
    }
}
