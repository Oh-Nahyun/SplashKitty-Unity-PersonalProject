using UnityEngine;

namespace SplashKitty.InGame
{
    public static class LilyPadArt
    {
        /// <summary>
        /// 텍스처 한 변 크기 (px)
        /// </summary>
        private const int Size = 192;

        /// <summary>
        /// 한 픽셀 크기 (텍스처 비율)
        /// </summary>
        private const float PixelUnits = 1f / Size;

        /// <summary>
        /// 가장자리가 부드럽게 흐려지는 폭 (px)
        /// </summary>
        private const float EdgeSoftnessPixels = 1.5f;

        /// <summary>
        /// 잎 반지름 (텍스처 비율)
        /// </summary>
        private const float Radius = 0.46f;

        /// <summary>
        /// 잎 홈 방향 (deg)
        /// </summary>
        private const float NotchDeg = 62f;

        /// <summary>
        /// 잎 가장자리에서 홈의 반각 (rad)
        /// </summary>
        private const float NotchHalfAngle = 0.2f;

        /// <summary>
        /// 잎맥 수
        /// </summary>
        private const int VeinCount = 11;

        /// <summary>
        /// 잎맥 두께 (px)
        /// </summary>
        private const float VeinWidthPixels = 2.2f;

        /// <summary>
        /// 잎맥 색 비율
        /// </summary>
        private const float VeinStrength = 0.55f;

        /// <summary>
        /// 가장자리 진한 테두리 폭 (텍스처 비율)
        /// </summary>
        private const float RimWidth = 0.03f;

        /// <summary>
        /// 가장자리 진한 테두리 색 비율
        /// </summary>
        private const float RimStrength = 0.75f;

        /// <summary>
        /// 수채 얼룩 색 비율
        /// </summary>
        private const float BlotStrength = 0.28f;

        /// <summary>
        /// 잎 기본 색
        /// </summary>
        private static readonly Color Base = new(0.45f, 0.70f, 0.34f);

        /// <summary>
        /// 잎 가장자리 색
        /// </summary>
        private static readonly Color Rim = new(0.24f, 0.47f, 0.22f);

        /// <summary>
        /// 잎 가운데 밝은 색
        /// </summary>
        private static readonly Color Center = new(0.66f, 0.84f, 0.46f);

        /// <summary>
        /// 잎맥 색
        /// </summary>
        private static readonly Color Vein = new(0.33f, 0.56f, 0.27f);

        /// <summary>
        /// 수채 얼룩 색
        /// </summary>
        private static readonly Color Blot = new(0.30f, 0.52f, 0.26f);

        /// <summary>
        /// 만들어 둔 연잎 스프라이트
        /// </summary>
        private static Sprite _sprite;

        /// <summary>
        /// 위에서 본 연잎 스프라이트, 폭 1유닛
        /// </summary>
        public static Sprite Sprite
        {
            get
            {
                if (_sprite == null)
                {
                    _sprite = ProceduralSprites.Create(Size, Size, Size, Shade);
                }
                return _sprite;
            }
        }

        private static Color Shade(float u, float v)
        {
            float x = u - 0.5f;
            float y = v - 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            float angle = Mathf.Atan2(y, x);
            float distance = LeafDistance(r, angle);
            float coverage = Mathf.Clamp01(0.5f - distance / (EdgeSoftnessPixels * PixelUnits));

            if (coverage <= 0f) return Color.clear;

            Color color = LeafColor(x, y, r, angle, distance);

            color.a = coverage;
            return color;
        }

        private static float LeafDistance(float r, float angle)
        {
            float wobble = 0.006f * Mathf.Sin(angle * 7f + 1.3f) + 0.004f * Mathf.Sin(angle * 13f);
            float notch = (AngleFromNotch(angle) - NotchHalfAngle * Mathf.Min(1f, r / Radius)) * r;

            return Mathf.Max(r - (Radius + wobble), -notch);
        }

        private static float AngleFromNotch(float angle)
        {
            float delta = angle - NotchDeg * Mathf.Deg2Rad;

            return Mathf.Abs(Mathf.Atan2(Mathf.Sin(delta), Mathf.Cos(delta)));
        }

        private static Color LeafColor(float x, float y, float r, float angle, float distance)
        {
            float t = Mathf.Clamp01(r / Radius);
            float blot = 0.5f + 0.5f * Mathf.Sin(x * 17f + Mathf.Sin(y * 11f) * 2f) * Mathf.Sin(y * 13f - x * 7f);
            float rim = Mathf.Clamp01(1f + distance / RimWidth);
            Color color = Color.Lerp(Center, Base, Mathf.Clamp01(t * 1.4f));

            color = Color.Lerp(color, Blot, blot * BlotStrength * t);
            color = Color.Lerp(color, Vein, VeinMask(r, angle) * VeinStrength);
            return Color.Lerp(color, Rim, rim * RimStrength);
        }

        private static float VeinMask(float r, float angle)
        {
            float veinPosition = (angle - NotchDeg * Mathf.Deg2Rad) / (2f * Mathf.PI) * VeinCount;
            float offVein = Mathf.Abs(veinPosition - Mathf.Round(veinPosition)) * r * 2f * Mathf.PI / VeinCount;
            float line = Mathf.Clamp01(1f - offVein / (VeinWidthPixels * PixelUnits));
            float fromCenter = Mathf.Clamp01((r - 0.04f) / 0.08f);
            float beforeRim = Mathf.Clamp01((Radius - 0.03f - r) / 0.05f);

            return line * fromCenter * beforeRim;
        }
    }
}
