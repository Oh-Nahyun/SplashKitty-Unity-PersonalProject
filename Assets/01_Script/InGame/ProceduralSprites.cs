using System;
using UnityEngine;

namespace SplashKitty.InGame
{
    public static class ProceduralSprites
    {
        /// <summary>
        /// 한 축의 슈퍼샘플 수
        /// </summary>
        private const int SuperSamples = 2;

        /// <summary>
        /// 찰박 물보라 가시 수
        /// </summary>
        private const int BurstSpikes = 12;

        /// <summary>
        /// 별 가장자리 선명도 (클수록 날카로움)
        /// </summary>
        private const float StarEdgeSharpness = 14f;

        /// <summary>
        /// 찰박 물보라 고리 안쪽 반지름 (텍스처 비율)
        /// </summary>
        private const float BurstRingInner = 0.26f;

        /// <summary>
        /// 찰박 물보라 고리 바깥쪽 반지름이자 가시 시작 반지름 (텍스처 비율)
        /// </summary>
        private const float BurstRingOuter = 0.3f;

        /// <summary>
        /// 찰박 물보라 가시 길이 (텍스처 비율)
        /// </summary>
        private const float BurstSpikeLength = 0.2f;

        /// <summary>
        /// 찰박 물보라 가시 뿌리 폭 (가시 간격 비율)
        /// </summary>
        private const float BurstSpikeWidth = 0.22f;

        /// <summary>
        /// 얇은 고리 안쪽 반지름 (텍스처 비율)
        /// </summary>
        private const float ThinRingInner = 0.485f;

        /// <summary>
        /// 고리 안쪽 반지름 (텍스처 비율)
        /// </summary>
        private const float RingInner = 0.42f;

        /// <summary>
        /// 텍스처 중심
        /// </summary>
        private static readonly Vector2 TextureCenter = new(0.5f, 0.5f);

        /// <summary>
        /// 물고기 꼬리 색
        /// </summary>
        private static readonly Color FishTailColor = new(0.9f, 0.9f, 0.9f, 1f);

        /// <summary>
        /// 고양이 코 색
        /// </summary>
        private static readonly Color CatNoseColor = new(1f, 0.6f, 0.7f, 1f);

        /// <summary>
        /// 얇은 고리 캐시
        /// </summary>
        private static Sprite _thinRing;

        /// <summary>
        /// 찰박 물보라 캐시
        /// </summary>
        private static Sprite _spikyBurst;

        /// <summary>
        /// 반짝임 캐시
        /// </summary>
        private static Sprite _star;

        /// <summary>
        /// 원 캐시
        /// </summary>
        private static Sprite _circle;

        /// <summary>
        /// 부드러운 원 캐시
        /// </summary>
        private static Sprite _softCircle;

        /// <summary>
        /// 고리 캐시
        /// </summary>
        private static Sprite _ring;

        /// <summary>
        /// 물고기 캐시
        /// </summary>
        private static Sprite _fish;

        /// <summary>
        /// 고양이 얼굴 캐시
        /// </summary>
        private static Sprite _cat;

        /// <summary>
        /// 지름 1유닛 얇은 고리
        /// </summary>
        public static Sprite ThinRing
        {
            get
            {
                if (_thinRing == null)
                {
                    _thinRing = Create(256, 256, 256, ShadeThinRing);
                }
                return _thinRing;
            }
        }

        /// <summary>
        /// 바깥쪽으로 뾰족한 물방울이 튀는 고리
        /// </summary>
        public static Sprite SpikyBurst
        {
            get
            {
                if (_spikyBurst == null)
                {
                    _spikyBurst = Create(256, 256, 256, ShadeSpikyBurst);
                }
                return _spikyBurst;
            }
        }

        /// <summary>
        /// 네 갈래 반짝임
        /// </summary>
        public static Sprite Star
        {
            get
            {
                if (_star == null)
                {
                    _star = Create(64, 64, 64, ShadeStar);
                }
                return _star;
            }
        }

        /// <summary>
        /// 지름 1유닛 원
        /// </summary>
        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    _circle = Create(128, 128, 128, ShadeCircle);
                }
                return _circle;
            }
        }

        /// <summary>
        /// 지름 1유닛, 가장자리로 갈수록 투명해지는 원
        /// </summary>
        public static Sprite SoftCircle
        {
            get
            {
                if (_softCircle == null)
                {
                    _softCircle = Create(64, 64, 64, ShadeSoftCircle);
                }
                return _softCircle;
            }
        }

        /// <summary>
        /// 지름 1유닛 고리
        /// </summary>
        public static Sprite Ring
        {
            get
            {
                if (_ring == null)
                {
                    _ring = Create(128, 128, 128, ShadeRing);
                }
                return _ring;
            }
        }

        /// <summary>
        /// 오른쪽을 보는 1 x 0.5 유닛 물고기
        /// </summary>
        public static Sprite Fish
        {
            get
            {
                if (_fish == null)
                {
                    _fish = Create(128, 64, 128, ShadeFish);
                }
                return _fish;
            }
        }

        /// <summary>
        /// 정면을 보는 1 x 1 유닛 고양이 얼굴
        /// </summary>
        public static Sprite Cat
        {
            get
            {
                if (_cat == null)
                {
                    _cat = Create(128, 128, 128, ShadeCat);
                }
                return _cat;
            }
        }

        internal static Sprite Create(int width, int height, float pixelsPerUnit, Func<float, float, Color> shader,
            Vector2? pivot = null)
        {
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "Procedural",
            };
            Color[] pixels = new Color[width * height];
            Rect rect = new(0, 0, width, height);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = SampleAntialiased(x, y, width, height, shader);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, rect, pivot ?? TextureCenter, pixelsPerUnit);
        }

        private static Color SampleAntialiased(int x, int y, int width, int height, Func<float, float, Color> shader)
        {
            const float sampleStep = 1f / SuperSamples;
            const float firstSampleOffset = sampleStep * 0.5f;
            Color premultipliedSum = Color.clear;

            for (int sy = 0; sy < SuperSamples; sy++)
            {
                for (int sx = 0; sx < SuperSamples; sx++)
                {
                    float u = (x + firstSampleOffset + sx * sampleStep) / width;
                    float v = (y + firstSampleOffset + sy * sampleStep) / height;
                    Color color = shader(u, v);
                    premultipliedSum += new Color(color.r * color.a, color.g * color.a, color.b * color.a, color.a);
                }
            }

            Color average = premultipliedSum / (SuperSamples * SuperSamples);
            if (average.a <= 0f) return Color.clear;

            return new Color(average.r / average.a, average.g / average.a, average.b / average.a, average.a);
        }

        private static Color ShadeThinRing(float u, float v) => ShadeRingBand(u, v, ThinRingInner);

        private static Color ShadeRing(float u, float v) => ShadeRingBand(u, v, RingInner);

        private static Color ShadeRingBand(float u, float v, float innerRadius)
        {
            float distance = Vector2.Distance(new Vector2(u, v), TextureCenter);
            return distance <= 0.5f && distance >= innerRadius ? Color.white : Color.clear;
        }

        private static Color ShadeSpikyBurst(float u, float v)
        {
            Vector2 fromCenter = new Vector2(u, v) - TextureCenter;
            float distance = fromCenter.magnitude;
            if (distance <= BurstRingOuter && distance >= BurstRingInner) return Color.white;

            bool isInSpikeBand = distance > BurstRingOuter && distance < BurstRingOuter + BurstSpikeLength;
            if (!isInSpikeBand) return Color.clear;

            float spikeIndex = Mathf.Atan2(fromCenter.y, fromCenter.x) / (Mathf.PI * 2f) * BurstSpikes;
            float distanceFromSpikeCenter = Mathf.Abs(spikeIndex - Mathf.Round(spikeIndex));
            float spikeWidth = Mathf.Lerp(BurstSpikeWidth, 0f, (distance - BurstRingOuter) / BurstSpikeLength);
            return distanceFromSpikeCenter < spikeWidth ? Color.white : Color.clear;
        }

        private static Color ShadeStar(float u, float v)
        {
            float x = Mathf.Abs(u - 0.5f) * 2f;
            float y = Mathf.Abs(v - 0.5f) * 2f;
            float insideAstroid = 1f - Mathf.Sqrt(x) - Mathf.Sqrt(y);
            // 투명한 쪽도 흰색으로 두어 경계에 어두운 선이 섞이지 않게 함
            return new Color(1f, 1f, 1f, Mathf.Clamp01(insideAstroid * StarEdgeSharpness + 0.5f));
        }

        private static Color ShadeCircle(float u, float v) =>
            InEllipse(u, v, 0.5f, 0.5f, 0.5f, 0.5f) ? Color.white : Color.clear;

        private static Color ShadeSoftCircle(float u, float v)
        {
            float normalizedDistance = Vector2.Distance(new Vector2(u, v), TextureCenter) * 2f;
            float alpha = Mathf.Clamp01(1f - normalizedDistance);
            return new Color(1f, 1f, 1f, alpha * alpha);
        }

        private static Color ShadeFish(float u, float v)
        {
            Vector2 point = new(u, v);
            bool isEye = InEllipse(u, v, 0.8f, 0.58f, 0.045f, 0.09f);
            bool isBody = InEllipse(u, v, 0.58f, 0.5f, 0.38f, 0.34f);
            bool isTail = InTriangle(point, new Vector2(0.02f, 0.1f), new Vector2(0.02f, 0.9f), new Vector2(0.28f, 0.5f));
            if (isEye) return Color.black;
            if (isBody) return ShadeFishBelly(v);
            if (isTail) return FishTailColor;

            return Color.clear;
        }

        private static Color ShadeFishBelly(float v)
        {
            float shade = Mathf.Lerp(0.82f, 1f, v);
            return new Color(shade, shade, shade, 1f);
        }

        private static Color ShadeCat(float u, float v)
        {
            Vector2 point = new(u, v);
            bool isEye = InEllipse(u, v, 0.37f, 0.45f, 0.045f, 0.06f) || InEllipse(u, v, 0.63f, 0.45f, 0.045f, 0.06f);
            bool isNose = InTriangle(point, new Vector2(0.46f, 0.36f), new Vector2(0.54f, 0.36f), new Vector2(0.5f, 0.31f));
            bool isHead = InEllipse(u, v, 0.5f, 0.42f, 0.36f, 0.32f);
            bool isEar = InTriangle(point, new Vector2(0.16f, 0.58f), new Vector2(0.2f, 0.96f), new Vector2(0.44f, 0.7f)) ||
                InTriangle(point, new Vector2(0.84f, 0.58f), new Vector2(0.8f, 0.96f), new Vector2(0.56f, 0.7f));
            if (isEye) return Color.black;
            if (isNose) return CatNoseColor;
            if (isHead || isEar) return Color.white;

            return Color.clear;
        }

        private static bool InEllipse(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx;
            float dy = (v - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
            bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3) =>
            (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
