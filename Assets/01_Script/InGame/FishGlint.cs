using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 전설·신화 물고기의 둘레에서 자리를 바꿔 가며 반짝이는 별
    /// </summary>
    public class FishGlint
    {
        /// <summary>
        /// 전설 등급
        /// </summary>
        private const int LegendaryRank = 5;

        /// <summary>
        /// 신화 등급
        /// </summary>
        private const int MythicRank = 6;

        /// <summary>
        /// 한 번 반짝이는 시간 (초)
        /// </summary>
        private const float Period = 1.4f;

        /// <summary>
        /// 별 크기에 대한 하얀 중심 크기 비율
        /// </summary>
        private const float CoreScale = 0.54f;

        /// <summary>
        /// 별 크기에 대한 빛 번짐 크기 비율
        /// </summary>
        private const float BloomScale = 2.4f;

        /// <summary>
        /// 물고기 몸길이의 절반 (물고기 길이 60 기준)
        /// </summary>
        private const float HalfLength = 30f;

        /// <summary>
        /// 회전 중심에서 몸 가운데까지의 앞뒤 거리 (앞이 +)
        /// </summary>
        private const float BodyCenter = -4f;

        /// <summary>
        /// 몸 테두리에서 별까지의 간격
        /// </summary>
        private const float Gap = 5f;

        /// <summary>
        /// 물고기 몸과 꼬리보다 뒤에 그리는 순서
        /// </summary>
        private const int BehindFishOrder = 0;

        /// <summary>
        /// 반짝일 때마다 둘레를 도는 비율 (황금비라 같은 자리가 반복되지 않음)
        /// </summary>
        private const float TurnPerCycle = 0.618f;

        /// <summary>
        /// 전설 등급 별: 황금빛 두 개
        /// </summary>
        private static readonly Style Legendary = new(
            new Color(1f, 0.9f, 0.5f), new Color(1f, 0.82f, 0.35f, 0.7f), 16f, 2);

        /// <summary>
        /// 신화 등급 별: 더 큰 분홍빛 세 개
        /// </summary>
        private static readonly Style Mythic = new(
            new Color(1f, 0.56f, 0.78f), new Color(1f, 0.45f, 0.72f, 0.7f), 23f, 3);

        /// <summary>
        /// 별이 붙는 물고기
        /// </summary>
        private readonly Transform _fish;

        /// <summary>
        /// 만들어 둔 별 목록, 귀한 물고기로 처음 쓰일 때 생성
        /// </summary>
        private readonly List<Twinkle> _twinkles = new();

        /// <summary>
        /// 지금 등급의 별 모양, 별이 없는 등급이면 null
        /// </summary>
        private Style _style;

        /// <summary>
        /// 물고기마다 다른 반짝임 시작 시점
        /// </summary>
        private float _seed;

        /// <summary>
        /// 별이 도는 타원의 반지름 (앞뒤, 좌우)
        /// </summary>
        private Vector2 _orbit;

        public FishGlint(Transform fish)
        {
            _fish = fish;
        }

        public void Setup(int rarityRank, float seed, float fishHeight)
        {
            _style = rarityRank switch
            {
                LegendaryRank => Legendary,
                MythicRank => Mythic,
                _ => null,
            };
            _seed = seed;
            _orbit = new Vector2(HalfLength + Gap, fishHeight * 0.5f + Gap);

            int count = _style?.Count ?? 0;

            while (_twinkles.Count < count)
            {
                _twinkles.Add(new Twinkle(_fish));
            }

            for (int i = 0; i < _twinkles.Count; i++)
            {
                _twinkles[i].SetVisible(i < count);
            }
        }

        public void Hide()
        {
            _style = null;
            foreach (Twinkle twinkle in _twinkles)
            {
                twinkle.SetVisible(false);
            }
        }

        public void Tick(float fishSize, float alpha)
        {
            if (_style == null) return;

            for (int i = 0; i < _style.Count; i++)
            {
                float time = Time.time / Period + _seed + (float)i / _style.Count;
                int cycle = Mathf.FloorToInt(time);
                float wave = Mathf.Sin((time - cycle) * Mathf.PI);

                _twinkles[i].Draw(_style, PickSpot(cycle, i), _style.Size * wave / fishSize, wave * alpha);
            }
        }

        /// <summary>
        /// 반짝일 때마다 바뀌는 몸 둘레의 자리
        /// </summary>
        private Vector2 PickSpot(int cycle, int index)
        {
            float turn = (cycle + _seed) * TurnPerCycle + (float)index / _style.Count;
            float angle = Mathf.Repeat(turn, 1f) * Mathf.PI * 2f;

            return new Vector2(BodyCenter + Mathf.Cos(angle) * _orbit.x, Mathf.Sin(angle) * _orbit.y);
        }

        private class Style
        {
            /// <summary>
            /// 별 색
            /// </summary>
            public readonly Color StarColor;

            /// <summary>
            /// 별 뒤로 번지는 빛 색
            /// </summary>
            public readonly Color BloomColor;

            /// <summary>
            /// 가장 커졌을 때 별 크기 (물고기 길이 60 기준)
            /// </summary>
            public readonly float Size;

            /// <summary>
            /// 번갈아 반짝이는 별 수
            /// </summary>
            public readonly int Count;

            public Style(Color starColor, Color bloomColor, float size, int count)
            {
                StarColor = starColor;
                BloomColor = bloomColor;
                Size = size;
                Count = count;
            }
        }

        private class Twinkle
        {
            /// <summary>
            /// 뒤로 번지는 빛, 색 있는 별, 하얀 중심
            /// </summary>
            private readonly SpriteRenderer _bloom, _star, _core;

            public Twinkle(Transform fish)
            {
                _bloom = PondArt.Layer(fish, "GlintBloom", BehindFishOrder);
                _bloom.sprite = ProceduralSprites.SoftCircle;
                _star = PondArt.Layer(fish, "Glint", BehindFishOrder);
                _star.sprite = ProceduralSprites.Star;
                _core = PondArt.Layer(fish, "GlintCore", BehindFishOrder);
                _core.sprite = ProceduralSprites.Star;
            }

            public void SetVisible(bool isVisible) => _bloom.enabled = _star.enabled = _core.enabled = isVisible;

            public void Draw(Style style, Vector2 spot, float size, float alpha)
            {
                Place(_bloom, spot, 1f, size * BloomScale, style.BloomColor, alpha);
                Place(_star, spot, 2f, size, style.StarColor, alpha);
                Place(_core, spot, 3f, size * CoreScale, Color.white, alpha);
            }

            private static void Place(SpriteRenderer layer, Vector2 spot, float front, float size,
                Color color, float alpha)
            {
                Transform transform = layer.transform;

                // 자리는 몸을 따라 돌고, 별 모양은 항상 똑바로 섬
                // 그리는 순서가 같으므로 앞뒤는 카메라 쪽으로 당긴 거리로 정함
                transform.localPosition = new Vector3(spot.x, spot.y, -front);
                transform.rotation = Quaternion.identity;
                transform.localScale = Vector3.one * size;
                color.a *= alpha;
                layer.color = color;
            }
        }
    }
}
