using UnityEngine;

namespace SplashKitty.InGame
{
    // 배경 오브젝트에 붙어 안개 호수 가장자리를 천천히 흘러가는 안개층
    public class MistFog : MonoBehaviour
    {
        /// <summary>
        /// 안개 텍스처 이름
        /// </summary>
        private const string FogTexture = "MistFog";

        /// <summary>
        /// 안개층 정렬 순서 (물고기, 물 표현 레이어 위, 고양이 아래)
        /// </summary>
        private const int FogOrder = 6;

        /// <summary>
        /// 안개가 덮는 크기 (배경 px, 배경 전체)
        /// </summary>
        private static readonly Vector2 FogSize = new(1672f, 941f);

        /// <summary>
        /// 겹쳐 흐르는 안개층 수
        /// </summary>
        private const int LayerCount = 2;

        /// <summary>
        /// 좌우로 흘러가는 폭 (배경 px)
        /// </summary>
        private const float DriftX = 46f;

        /// <summary>
        /// 위아래로 흘러가는 폭 (배경 px)
        /// </summary>
        private const float DriftY = 12f;

        /// <summary>
        /// 좌우 흐름 한 바퀴 시간 (초)
        /// </summary>
        private const float DriftPeriodX = 38f;

        /// <summary>
        /// 위아래 흐름 한 바퀴 시간 (초)
        /// </summary>
        private const float DriftPeriodY = 53f;

        /// <summary>
        /// 짙어졌다 옅어지는 한 바퀴 시간 (초)
        /// </summary>
        private const float BreathPeriod = 17f;

        /// <summary>
        /// 안개층 기본 불투명도
        /// </summary>
        private const float BaseAlpha = 0.6f;

        /// <summary>
        /// 짙어졌다 옅어지는 폭
        /// </summary>
        private const float BreathAlpha = 0.25f;

        /// <summary>
        /// 안개층 렌더러
        /// </summary>
        private SpriteRenderer[] _layers;

        public void Build()
        {
            Sprite sprite = PondArt.Get(FogTexture);
            _layers = new SpriteRenderer[LayerCount];

            for (int i = 0; i < LayerCount; i++)
            {
                SpriteRenderer layer = PondArt.Layer(transform, FogTexture, FogOrder);

                PondArt.Place(layer, sprite, FogSize.x, FogSize.y);
                // 두 번째 층은 좌우를 뒤집어 같은 무늬가 겹쳐 보이지 않게 함
                layer.flipX = i % 2 == 1;
                _layers[i] = layer;
            }
            Update();
        }

        public void SetVisible(bool visible)
        {
            enabled = visible;
            foreach (SpriteRenderer layer in _layers)
            {
                layer.enabled = visible;
            }
        }

        private void Update()
        {
            float time = Time.time;

            for (int i = 0; i < _layers.Length; i++)
            {
                // 층마다 반대 방향, 다른 위상으로 흐름
                float phase = i * Mathf.PI;
                float x = Mathf.Sin(time * Mathf.PI * 2f / DriftPeriodX + phase) * DriftX;
                float y = Mathf.Sin(time * Mathf.PI * 2f / DriftPeriodY + phase * 0.5f) * DriftY;
                float alpha = BaseAlpha + Mathf.Sin(time * Mathf.PI * 2f / BreathPeriod + phase) * BreathAlpha;

                _layers[i].transform.localPosition = new Vector3(x, y, 0f);
                _layers[i].color = new Color(1f, 1f, 1f, alpha);
            }
        }
    }
}
