using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 물 효과(물살, 튜브 물결, 물보라, 공명) 셰이더가 함께 쓰는 무늬 텍스처. 픽셀마다 하던 난수 계산을 처음 한 번만 하고 구워 둠
    /// </summary>
    internal static class SplashNoise
    {
        /// <summary>
        /// 무늬가 반복되는 격자점 수 (셰이더와 같음)
        /// </summary>
        private const int Size = 256;

        private static readonly int NoiseId = Shader.PropertyToID("_SplashNoise");

        private static Texture2D _texture;

        /// <summary>
        /// 텍스처가 없으면 만들어 모든 셰이더에 넘김
        /// </summary>
        public static void Prepare()
        {
            if (_texture) return;

            _texture = new Texture2D(Size, Size, TextureFormat.R8, false, true)
            {
                name = "SplashNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear,
            };
            var values = new byte[Size * Size];
            for (int i = 0; i < values.Length; i++) values[i] = (byte)(Hash(i % Size, i / Size) * 255 + .5f);
            _texture.SetPixelData(values, 0);
            _texture.Apply(false, true);
            Shader.SetGlobalTexture(NoiseId, _texture);
        }

        // PawSplash.cginc의 Hash와 같은 식
        private static float Hash(float x, float y)
        {
            float a = Mathf.Repeat(x * .1031f, 1), b = Mathf.Repeat(y * .1030f, 1), c = Mathf.Repeat(x * .0973f, 1);
            float shift = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            return Mathf.Repeat((a + shift + b + shift) * (c + shift), 1);
        }
    }
}
