using UnityEngine;

namespace SplashKitty.InGame
{
    // 버드나무 줄기, 갈대처럼 한쪽이 붙박인 그림을 바람에 흔들리게 하는 셰이더 연결
    internal static class SwayArt
    {
        /// <summary>
        /// 흔들림 셰이더 리소스 경로
        /// </summary>
        private const string ShaderPath = "Pond/Sway";

        /// <summary>
        /// 흔들림 그림이 함께 쓰는 머티리얼
        /// </summary>
        private static Material _material;

        private static readonly int CellMinId = Shader.PropertyToID("_CellMin");
        private static readonly int CellSizeId = Shader.PropertyToID("_CellSize");
        private static readonly int AnchorId = Shader.PropertyToID("_Anchor");
        private static readonly int ReachId = Shader.PropertyToID("_Reach");
        private static readonly int AmplitudeId = Shader.PropertyToID("_Amplitude");
        private static readonly int SpeedId = Shader.PropertyToID("_Speed");
        private static readonly int WaveId = Shader.PropertyToID("_Wave");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");

        /// <summary>
        /// 흔들림 설정
        /// </summary>
        public struct Settings
        {
            /// <summary>
            /// 움직이지 않는 선 (그림 안 세로 비율, 아래 0 ~ 위 1)
            /// </summary>
            public float Anchor;

            /// <summary>
            /// 고정선에서 이만큼 떨어지면 가장 크게 흔들림 (그림 안 세로 비율)
            /// </summary>
            public float Reach;

            /// <summary>
            /// 가장 크게 흔들리는 폭 (그림 안 가로 비율)
            /// </summary>
            public float Amplitude;

            /// <summary>
            /// 흔들리는 빠르기
            /// </summary>
            public float Speed;

            /// <summary>
            /// 높이를 따라 번지는 물결 수
            /// </summary>
            public float Wave;

            /// <summary>
            /// 그림마다 엇갈리는 위상
            /// </summary>
            public float Phase;
        }

        public static void Apply(SpriteRenderer renderer, Settings settings)
        {
            if (_material == null)
            {
                Shader shader = Resources.Load<Shader>(ShaderPath);
                if (shader == null) return;
                _material = new Material(shader);
            }

            Sprite sprite = renderer.sprite;
            Texture texture = sprite.texture;
            Rect rect = sprite.textureRect;
            MaterialPropertyBlock block = new();

            renderer.sharedMaterial = _material;
            renderer.GetPropertyBlock(block);
            // 아틀라스 칸 안에서만 흔들리도록 칸 범위를 넘김
            block.SetVector(CellMinId, new Vector4(rect.x / texture.width, rect.y / texture.height));
            block.SetVector(CellSizeId, new Vector4(rect.width / texture.width, rect.height / texture.height));
            block.SetFloat(AnchorId, settings.Anchor);
            block.SetFloat(ReachId, settings.Reach);
            block.SetFloat(AmplitudeId, settings.Amplitude);
            block.SetFloat(SpeedId, settings.Speed);
            block.SetFloat(WaveId, settings.Wave);
            block.SetFloat(PhaseId, settings.Phase);
            renderer.SetPropertyBlock(block);
        }
    }
}
