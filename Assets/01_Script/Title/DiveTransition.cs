using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.InGame;
using UnityEngine;

namespace SplashKitty.Title
{
    /// <summary>
    /// 연못으로 풍덩 빠지는 화면 전환. 인게임 등장 연출의 첫 장면(깊은 물속)에서 끝나 자연스럽게 이어짐
    /// </summary>
    public static class DiveTransition
    {
        /// <summary>
        /// 물에 완전히 잠길 때까지 걸리는 시간 (초)
        /// </summary>
        private const float Duration = 1.5f;

        /// <summary>
        /// 타이틀 UI가 사라지는 시간 (초)
        /// </summary>
        private const float FadeTime = .35f;

        /// <summary>
        /// 한 프레임 최대 시간 (초)
        /// </summary>
        private const float MaxDeltaTime = 1f / 30f;

        /// <summary>
        /// 수면선 높이. 한 번 찰랑인 뒤 화면을 덮으며 차오름
        /// </summary>
        private static readonly AnimationCurve LineCurve = WaterLens.Smooth((0, -.15f), (.45f, .3f), (.65f, .22f), (1.25f, 1.6f));

        /// <summary>
        /// 물이 탁해지는 정도
        /// </summary>
        private static readonly AnimationCurve MurkCurve = WaterLens.Smooth((.5f, .3f), (Duration, 1));

        /// <summary>
        /// 물속으로 고개를 숙이며 다가가는 정도
        /// </summary>
        private static readonly AnimationCurve LeanCurve = WaterLens.Smooth((0, 0), (1.25f, 1));

        public static async Task PlayAsync(Camera targetCamera, Color waterColor, Action<float> setUiAlpha, CancellationToken token)
        {
            WaterLens lens = WaterLens.Attach(targetCamera);
            float time = 0;

            if (lens != null) lens.WaterColor = waterColor;
            while (time < Duration)
            {
                if (lens != null)
                {
                    lens.Line = LineCurve.Evaluate(time);
                    lens.Murk = MurkCurve.Evaluate(time);
                    lens.Zoom = lens.Pitch = LeanCurve.Evaluate(time);
                }

                setUiAlpha(1 - Mathf.Clamp01(time / FadeTime));
                await Awaitable.NextFrameAsync(token);
                time += Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);
            }
        }
    }
}
