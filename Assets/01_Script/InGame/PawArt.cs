using UnityEngine;

namespace SplashKitty.InGame
{
    public static class PawArt
    {
        /// <summary>
        /// 1유닛 텍스처 크기 (px)
        /// </summary>
        private const int Size = 112;

        /// <summary>
        /// 발끝 텍스처 높이 (px)
        /// </summary>
        private const int HandHeight = 96;

        /// <summary>
        /// 발끝 텍스처 높이 (유닛)
        /// </summary>
        private const float HandHeightUnits = HandHeight / (float)Size;

        /// <summary>
        /// 텍스처 한 픽셀 크기 (유닛)
        /// </summary>
        private const float PixelUnits = 1f / Size;

        /// <summary>
        /// 발끝 피벗 높이 (유닛)
        /// </summary>
        private const float PadCenterY = 0.38f;

        /// <summary>
        /// 팔 절반 폭 (유닛)
        /// </summary>
        private const float ArmHalfWidth = 0.34f;

        /// <summary>
        /// 발끝 텍스처에서 팔 토막이 시작하는 높이 (유닛)
        /// </summary>
        private const float ArmBottomY = 0.40f;

        /// <summary>
        /// 팔과 발끝을 섞는 부드러운 정도 (유닛)
        /// </summary>
        private const float ArmPawBlend = 0.08f;

        /// <summary>
        /// 가장자리 안티앨리어싱 폭 (px)
        /// </summary>
        private const float EdgeSoftnessPixels = 1.5f;

        /// <summary>
        /// 털 기본 색
        /// </summary>
        private static readonly Color Fur = new(0.16f, 0.14f, 0.14f);

        /// <summary>
        /// 털 가장자리 색
        /// </summary>
        private static readonly Color FurEdge = new(0.07f, 0.06f, 0.06f);

        /// <summary>
        /// 털 밝은 부분 색
        /// </summary>
        private static readonly Color FurLight = new(0.30f, 0.27f, 0.27f);

        /// <summary>
        /// 발바닥 젤리 색
        /// </summary>
        private static readonly Color Bean = new(0.36f, 0.34f, 0.36f);

        /// <summary>
        /// 발바닥 젤리 반사광 색
        /// </summary>
        private static readonly Color BeanLight = new(0.55f, 0.52f, 0.54f);

        /// <summary>
        /// 발끝 스프라이트와 휴식 앞발 스프라이트 피벗
        /// </summary>
        private static readonly Vector2 PadPivot = new(0.5f, PadCenterY / HandHeightUnits);

        /// <summary>
        /// 팔 스프라이트 피벗
        /// </summary>
        private static readonly Vector2 ArmPivot = new(0.5f, 0f);

        /// <summary>
        /// 만들어 둔 발끝 스프라이트
        /// </summary>
        private static Sprite _hand;

        /// <summary>
        /// 만들어 둔 팔 스프라이트
        /// </summary>
        private static Sprite _arm;

        /// <summary>
        /// 만들어 둔 휴식 앞발 스프라이트
        /// </summary>
        private static Sprite _rest;

        /// <summary>
        /// 발바닥 젤리가 보이는 발끝 스프라이트
        /// </summary>
        public static Sprite Hand
        {
            get
            {
                if (_hand == null)
                {
                    _hand = ProceduralSprites.Create(Size, HandHeight, Size, ShadeHand, PadPivot);
                }

                return _hand;
            }
        }

        /// <summary>
        /// 튜브에 올려 둔 발등 쪽 앞발 스프라이트
        /// </summary>
        public static Sprite Rest
        {
            get
            {
                if (_rest == null)
                {
                    _rest = ProceduralSprites.Create(Size, HandHeight, Size, ShadeRest, PadPivot);
                }

                return _rest;
            }
        }

        /// <summary>
        /// 세로로 늘려 쓰는 팔 토막 스프라이트
        /// </summary>
        public static Sprite Arm
        {
            get
            {
                if (_arm == null)
                {
                    _arm = ProceduralSprites.Create(Size, Size, Size, ShadeArm, ArmPivot);
                }

                return _arm;
            }
        }

        private static Color ShadeHand(float u, float v)
        {
            float x = u - 0.5f;
            float y = v * HandHeightUnits;
            float arm = ArmDistance(x, y);
            float paw = EllipseDistance(x, y - 0.38f, 0.45f, 0.36f);
            float angle = Mathf.Atan2(y - 0.6f, x);
            float furNoise = 0.0045f * Mathf.Sin(angle * 26f) + 0.003f * Mathf.Sin(y * 70f + x * 30f);
            float d = SmoothMin(arm, paw, ArmPawBlend) + furNoise;
            float coverage = EdgeCoverage(d);

            if (coverage <= 0f) return Color.clear;

            Color color = PaintBeans(FurColor(x, y, d), x, y);

            color.a = coverage;
            return color;
        }

        private static Color PaintBeans(Color fur, float x, float y)
        {
            float bean = BeanMask(x, y);

            if (bean <= 0f) return fur;

            float shineX = x + 0.03f;
            float shineY = y - 0.42f;
            float shine = Mathf.Clamp01(1f - (shineX * shineX + shineY * shineY) / 0.02f);
            Color beanColor = Color.Lerp(Bean, BeanLight, shine * 0.6f);

            return Color.Lerp(fur, beanColor, bean);
        }

        private static Color ShadeRest(float u, float v)
        {
            float x = u - 0.5f;
            float y = v * HandHeightUnits;
            float arm = ArmDistance(x, y);
            float paw = EllipseDistance(x, y - 0.36f, 0.44f, 0.34f);
            float furNoise = 0.0045f * Mathf.Sin(Mathf.Atan2(y - 0.6f, x) * 26f);
            float d = SmoothMin(arm, paw, ArmPawBlend) + furNoise;
            float coverage = EdgeCoverage(d);

            if (coverage <= 0f) return Color.clear;

            Color color = Color.Lerp(FurColor(x, y, d), FurEdge, ToeGrooveMask(x, y) * 0.9f);
            float fadeTowardBody = Mathf.Clamp01((HandHeightUnits - y) / 0.25f);

            color.a = coverage * fadeTowardBody;
            return color;
        }

        private static float ToeGrooveMask(float x, float y)
        {
            float groove = 0f;

            for (int i = -1; i <= 1; i++)
            {
                float gx = x - i * 0.14f;
                float g = Mathf.Clamp01(1f - Mathf.Abs(gx) / (2.2f * PixelUnits)) * Mathf.Clamp01((0.22f - y) / 0.08f);

                groove = Mathf.Max(groove, g);
            }

            return groove;
        }

        private static Color ShadeArm(float u, float v)
        {
            float x = u - 0.5f;
            float d = Mathf.Abs(x) - ArmHalfWidth + 0.004f * Mathf.Sin(v * 40f);
            float coverage = EdgeCoverage(d);

            if (coverage <= 0f) return Color.clear;

            Color color = FurColor(x, 0.6f, d);
            float fadeAtSeam = Mathf.Clamp01((1f - v) / 0.12f + 0.25f);

            color.a = coverage * fadeAtSeam;
            return color;
        }

        private static float ArmDistance(float x, float y) => Mathf.Max(Mathf.Abs(x) - ArmHalfWidth, ArmBottomY - y);

        private static float EdgeCoverage(float distance) =>
            Mathf.Clamp01(0.5f - distance / (EdgeSoftnessPixels * PixelUnits));

        private static Color FurColor(float x, float y, float d)
        {
            float edge = Mathf.Clamp01(1f + d / 0.035f);
            float light = Mathf.Clamp01(1f - Mathf.Abs(x + 0.13f) / 0.22f) * Mathf.Clamp01((y - 0.25f) / 0.6f);
            float grain = 0.12f * (0.5f + 0.5f * Mathf.Sin(x * 95f + y * 6f)) * Mathf.Clamp01((y - 0.5f) / 0.4f);
            Color color = Color.Lerp(Fur, FurLight, light * 0.45f);

            color = Color.Lerp(color, FurEdge, grain);
            return Color.Lerp(color, FurEdge, edge * 0.6f);
        }

        private static float BeanMask(float x, float y)
        {
            float d = EllipseDistance(x, y - 0.40f, 0.15f, 0.11f);

            d = Mathf.Min(d, EllipseDistance(x + 0.235f, y - 0.215f, 0.07f, 0.065f));
            d = Mathf.Min(d, EllipseDistance(x + 0.09f, y - 0.135f, 0.072f, 0.068f));
            d = Mathf.Min(d, EllipseDistance(x - 0.09f, y - 0.135f, 0.072f, 0.068f));
            d = Mathf.Min(d, EllipseDistance(x - 0.235f, y - 0.215f, 0.07f, 0.065f));
            return EdgeCoverage(d);
        }

        private static float EllipseDistance(float x, float y, float rx, float ry)
        {
            float k = Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry));

            return (k - 1f) * Mathf.Min(rx, ry);
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);

            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }
    }
}
