using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 카메라 앞에 물을 채우는 화면 효과 (물속, 수면선, 물막, 물방울). 수치는 연출 쪽에서 매 프레임 정함
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WaterLens : MonoBehaviour
    {
        /// <summary>
        /// 물막이 다 흘러내렸을 때 값
        /// </summary>
        public const float Drained = -.55f;

        /// <summary>
        /// 효과 셰이더 리소스 경로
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
        /// 물속에서 시선이 가장 가까운 확대 배율
        /// </summary>
        private const float SubmergedZoom = 1.22f;

        /// <summary>
        /// 물속에서 고개가 기우는 최대 각도 (rad)
        /// </summary>
        private const float MaxRoll = .045f;

        /// <summary>
        /// 로딩으로 프레임이 끊겨도 물결이 튀지 않게 하는 한 프레임 최대 시간 (초)
        /// </summary>
        private const float MaxDeltaTime = 1f / 30f;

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
        /// 물결과 기포가 움직이는 시각 (초, 씬이 바뀌어도 기포가 이어지도록 공유)
        /// </summary>
        private static float _clock;

        /// <summary>
        /// 효과 머티리얼
        /// </summary>
        private Material _material;

        /// <summary>
        /// 물속 색
        /// </summary>
        public Color WaterColor { get; set; } = new(.06f, .52f, .56f);

        /// <summary>
        /// 수면선 높이 (화면 아래 0, 위 1)
        /// </summary>
        public float Line { get; set; }

        /// <summary>
        /// 물막이 흘러내린 높이 (1.1: 화면 전체, Drained: 없음)
        /// </summary>
        public float Drain { get; set; } = Drained;

        /// <summary>
        /// 화면에 맺힌 물방울 양 (0~1)
        /// </summary>
        public float Wet { get; set; }

        /// <summary>
        /// 물이 탁해 앞이 가려지는 정도 (0~1)
        /// </summary>
        public float Murk { get; set; }

        /// <summary>
        /// 물 밖에서 초점이 흐린 정도 (0~1)
        /// </summary>
        public float Focus { get; set; }

        /// <summary>
        /// 시선 높이 (1: 아래를 봄, 0: 정면, 음수: 위를 봄)
        /// </summary>
        public float Pitch { get; set; }

        /// <summary>
        /// 화면 확대 정도 (1: 물속, 0: 평소)
        /// </summary>
        public float Zoom { get; set; }

        /// <summary>
        /// 카메라에 효과를 붙임 (셰이더를 쓸 수 없으면 null)
        /// </summary>
        public static WaterLens Attach(Camera targetCamera)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null || !shader.isSupported) return null;

            WaterLens lens = targetCamera.gameObject.AddComponent<WaterLens>();
            lens._material = new Material(shader);
            return lens;
        }

        /// <summary>
        /// 지점마다 멈췄다 부드럽게 이어지는 곡선
        /// </summary>
        public static AnimationCurve Smooth(params (float Time, float Value)[] points)
        {
            Keyframe[] keys = new Keyframe[points.Length];

            for (int i = 0; i < points.Length; i++) keys[i] = new Keyframe(points[i].Time, points[i].Value, 0, 0);
            return new AnimationCurve(keys);
        }

        private void Update() => _clock += Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);

        private void OnDestroy()
        {
            if (_material) Destroy(_material);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            float zoom = Mathf.Lerp(1, SubmergedZoom, Zoom);
            // 확대로 생긴 여백 안에서만 시선을 움직여 화면 밖이 보이지 않게 함
            float margin = (1 - 1 / zoom) * .5f;
            float slack = margin / ((1 - 1 / SubmergedZoom) * .5f);
            Vector4 view = new(Mathf.Sin(_clock * 1.3f) * margin * .3f, -Pitch * margin * .6f, zoom,
                Mathf.Sin(_clock * 1.7f + .6f) * MaxRoll * slack);

            _material.SetColor(WaterColorId, WaterColor);
            _material.SetVector(ViewId, view);
            _material.SetFloat(ClockId, _clock);
            _material.SetFloat(AspectId, (float)source.width / source.height);
            _material.SetFloat(LineId, Line);
            _material.SetFloat(DrainId, Drain);
            _material.SetFloat(MurkId, Murk);
            _material.SetFloat(WetId, Wet);
            _material.SetFloat(FocusId, Focus);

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
    }
}
