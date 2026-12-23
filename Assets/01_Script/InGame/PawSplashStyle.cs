using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 찰박 물보라의 모양 (길이는 찰박 반경의 배율)
    /// </summary>
    internal sealed class PawSplashStyle
    {
        /// <summary>
        /// 물 왕관 높이
        /// </summary>
        public float Height { get; private set; }

        /// <summary>
        /// 물 왕관이 벌어지는 넓이
        /// </summary>
        public float Width { get; private set; }

        /// <summary>
        /// 물 왕관 갈래 수
        /// </summary>
        public int Tongues { get; private set; }

        /// <summary>
        /// 물 왕관이 솟았다 가라앉는 시간 (초)
        /// </summary>
        public float Duration { get; private set; }

        /// <summary>
        /// 물 왕관 진하기 (0~1)
        /// </summary>
        public float Opacity { get; private set; }

        /// <summary>
        /// 거품 양 (1: 보통)
        /// </summary>
        public float Foam { get; private set; }

        /// <summary>
        /// 튀는 물방울 수
        /// </summary>
        public int Drops { get; private set; }

        /// <summary>
        /// 물방울 크기
        /// </summary>
        public float DropSize { get; private set; }

        /// <summary>
        /// 거품 많은 왕관
        /// </summary>
        public static readonly PawSplashStyle Foamy = new()
        {
            Height = .5f, Width = 1f, Tongues = 9, Duration = .42f, Opacity = .8f, Foam = 1.2f, Drops = 9, DropSize = .105f,
        };

        /// <summary>
        /// 낮은 왕관
        /// </summary>
        private static readonly PawSplashStyle Low = new()
        {
            Height = .5f, Width = 1f, Tongues = 9, Duration = .44f, Opacity = 1f, Foam = .86f, Drops = 9, DropSize = .105f,
        };

        /// <summary>
        /// 높은 왕관
        /// </summary>
        private static readonly PawSplashStyle High = new()
        {
            Height = 1f, Width = .86f, Tongues = 7, Duration = .5f, Opacity = 1f, Foam = .8f, Drops = 10, DropSize = .115f,
        };

        /// <summary>
        /// 넓은 왕관
        /// </summary>
        private static readonly PawSplashStyle Wide = new()
        {
            Height = .6f, Width = 1.3f, Tongues = 11, Duration = .48f, Opacity = 1f, Foam = .88f, Drops = 14, DropSize = .09f,
        };

        private static readonly PawSplashStyle[] Crowns = { Low, High, Wide };

        /// <summary>
        /// 낮은, 높은, 넓은 왕관 가운데 하나를 고름
        /// </summary>
        public static PawSplashStyle PickCrown() => Crowns[Random.Range(0, Crowns.Length)];
    }
}
