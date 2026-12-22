using System;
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
        /// 연출 셰이더 리소스 경로
        /// </summary>
        private const string ShaderPath = "Pond/Surfacing";

        /// <summary>
        /// 최종 합성 패스 번호
        /// </summary>
        private const int CompositePass = 0;

        /// <summary>
        /// 흐림 패스 번호
        /// </summary>
        private const int BlurPass = 1;

        /// <summary>
        /// 흐린 화면의 축소 배율
        /// </summary>
        private const int BlurDownsample = 4;

        /// <summary>
        /// 흐림 반복 횟수 (매번 앞뒤로 두 번 그림)
        /// </summary>
        private const int BlurIterations = 2;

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
        /// 고개를 드는 동안 시선이 가장 가까운 확대 배율
        /// </summary>
        private const float SubmergedZoom = 1.22f;

        /// <summary>
        /// 물속에서 고개가 기우는 최대 각도 (rad)
        /// </summary>
        private const float MaxRoll = .045f;

        /// <summary>
        /// 클릭으로 건너뛸 때 빨리 감는 배율
        /// </summary>
        private const float SkipSpeed = 5f;

        /// <summary>
        /// 씬을 넘어올 때 누른 클릭을 건너뛰기로 읽지 않는 시간 (초)
        /// </summary>
        private const float SkipGuard = .35f;

        /// <summary>
        /// 로딩으로 프레임이 끊겨도 연출이 건너뛰지 않게 하는 한 프레임 최대 시간 (초)
        /// </summary>
        private const float MaxDeltaTime = 1f / 30f;

        /// <summary>
        /// 지역 물빛을 알기 전 기본 물 색
        /// </summary>
        private static readonly Color DefaultWaterColor = new(.06f, .52f, .56f);

        /// <summary>
        /// 수면선 높이 (화면 아래 0, 위 1). 수면에서 한 번 출렁인 뒤 화면 아래로 빠짐
        /// </summary>
        private static readonly AnimationCurve LineCurve = Smooth((0, 1.6f), (1.35f, 1.12f), (1.8f, .5f), (2.08f, .64f), (2.6f, -.2f));

        /// <summary>
        /// 시선 높이 (1: 아래를 봄, 0: 정면). 고개를 들다 살짝 지나친 뒤 돌아옴
        /// </summary>
        private static readonly AnimationCurve PitchCurve = Smooth((0, 1), (1.2f, .7f), (2.4f, -.75f), (3.3f, 0));

        /// <summary>
        /// 화면 확대 정도 (1: 물속, 0: 평소)
        /// </summary>
        private static readonly AnimationCurve ZoomCurve = Smooth((0, 1), (1.4f, .85f), (3.5f, 0));

        /// <summary>
        /// 물이 탁해 연못이 가려지는 정도
        /// </summary>
        private static readonly AnimationCurve MurkCurve = Smooth((0, 1), (.3f, .95f), (1.6f, .3f));

        /// <summary>
        /// 물 밖에서 초점이 흐린 정도
        /// </summary>
        private static readonly AnimationCurve FocusCurve = Smooth((2, .9f), (3.5f, 0));

        private static readonly int BlurTexId = Shader.PropertyToID("_BlurTex");
        private static readonly int BlurStepId = Shader.PropertyToID("_BlurStep");
        private static readonly int WaterColorId = Shader.PropertyToID("_WaterColor");
        private static readonly int ViewId = Shader.PropertyToID("_View");
        private static readonly int ClockId = Shader.PropertyToID("_Clock");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int LineId = Shader.PropertyToID("_Line");
        private static readonly int DrainId = Shader.PropertyToID("_Drain");
        private static readonly int MurkId = Shader.PropertyToID("_Murk");
        private static readonly int WetId = Shader.PropertyToID("_Wet");
        private static readonly int FocusId = Shader.PropertyToID("_Focus");

        /// <summary>
        /// 연출 머티리얼
        /// </summary>
        private Material _material;

        /// <summary>
        /// 물속 색
        /// </summary>
        private Color _waterColor = DefaultWaterColor;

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
        /// 물결과 물방울이 움직이는 시각 (초, 로딩 중에도 흐름)
        /// </summary>
        private float _clock;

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
        public static SurfacingIntro Begin(Camera targetCamera)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null || !shader.isSupported) return null;

            SurfacingIntro intro = targetCamera.gameObject.AddComponent<SurfacingIntro>();
            intro._material = new Material(shader);
            return intro;
        }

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

            _clock += dt;
            if (!_isRising) return;

            if (!_isUnlocked && _clock > SkipGuard && Input.anyKeyDown) _isSkipping = true;
            _time += _isSkipping && !_isUnlocked ? dt * SkipSpeed : dt;

            if (_time >= RevealStart && _time - dt * SkipSpeed < RevealEnd)
            {
                _reveal(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RevealStart, RevealEnd, _time)));
            }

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
            if (_material) Destroy(_material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            float zoom = Mathf.Lerp(1, SubmergedZoom, ZoomCurve.Evaluate(_time));
            // 확대로 생긴 여백 안에서만 시선을 움직여 화면 밖이 보이지 않게 함
            float margin = (1 - 1 / zoom) * .5f;
            float slack = margin / ((1 - 1 / SubmergedZoom) * .5f);
            Vector4 view = new(Mathf.Sin(_clock * 1.3f) * margin * .3f, -PitchCurve.Evaluate(_time) * margin * .6f, zoom,
                Mathf.Sin(_clock * 1.7f + .6f) * MaxRoll * slack);

            _material.SetColor(WaterColorId, _waterColor);
            _material.SetVector(ViewId, view);
            _material.SetFloat(ClockId, _clock);
            _material.SetFloat(AspectId, (float)source.width / source.height);
            _material.SetFloat(LineId, LineCurve.Evaluate(_time));
            _material.SetFloat(DrainId, Mathf.Lerp(1.1f, -.55f, Mathf.InverseLerp(DrainStart, DrainEnd, _time)));
            _material.SetFloat(MurkId, MurkCurve.Evaluate(_time));
            _material.SetFloat(WetId, 1 - Mathf.InverseLerp(DryStart, Duration, _time));
            _material.SetFloat(FocusId, FocusCurve.Evaluate(_time));

            RenderTexture blurred = Blur(source);
            _material.SetTexture(BlurTexId, blurred);
            Graphics.Blit(source, destination, _material, CompositePass);
            RenderTexture.ReleaseTemporary(blurred);
        }

        private RenderTexture Blur(RenderTexture source)
        {
            int width = Mathf.Max(1, source.width / BlurDownsample);
            int height = Mathf.Max(1, source.height / BlurDownsample);
            RenderTexture current = RenderTexture.GetTemporary(width, height, 0, source.format);
            RenderTexture swap = RenderTexture.GetTemporary(width, height, 0, source.format);

            _material.SetFloat(BlurStepId, 1.5f);
            Graphics.Blit(source, current, _material, BlurPass);
            for (int i = 0; i < BlurIterations; i++)
            {
                _material.SetFloat(BlurStepId, 1 + i);
                Graphics.Blit(current, swap, _material, BlurPass);
                _material.SetFloat(BlurStepId, 1.5f + i);
                Graphics.Blit(swap, current, _material, BlurPass);
            }

            RenderTexture.ReleaseTemporary(swap);
            return current;
        }

        private static AnimationCurve Smooth(params (float Time, float Value)[] points)
        {
            Keyframe[] keys = new Keyframe[points.Length];

            for (int i = 0; i < points.Length; i++) keys[i] = new Keyframe(points[i].Time, points[i].Value, 0, 0);
            return new AnimationCurve(keys);
        }
    }
}
