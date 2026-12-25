using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 물살과 물보라가 많이 겹칠수록 이미 퍼진 것부터 빨리 흩어지게 하는 규칙. 겹쳐서 구분되지 않는 효과를 오래 그리지 않음
    /// </summary>
    internal static class WaterCrowd
    {
        /// <summary>
        /// 이 수까지는 원래 속도로 흩어짐
        /// </summary>
        private const float CalmCount = 24f;

        /// <summary>
        /// 가장 많이 겹쳤을 때 흩어지는 속도 배율
        /// </summary>
        private const float MaxFadeSpeed = 4f;

        /// <summary>
        /// 흩어지는 속도 배율. count: 연못에 보이는 같은 효과의 수
        /// </summary>
        public static float FadeSpeed(int count) => Mathf.Clamp(count / CalmCount, 1f, MaxFadeSpeed);
    }
}
