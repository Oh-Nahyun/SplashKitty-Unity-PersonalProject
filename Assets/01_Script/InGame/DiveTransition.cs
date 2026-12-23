using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Core;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 연못으로 풍덩 빠지는 화면 전환 (게임 시작, 연못 이동, 나가기). 등장 연출의 첫 장면(깊은 물속)에서 끝나 자연스럽게 이어짐
    /// </summary>
    public static class DiveTransition
    {
        /// <summary>
        /// 물에 완전히 잠길 때까지 걸리는 시간 (초)
        /// </summary>
        private const float Duration = 1.5f;

        /// <summary>
        /// UI가 사라지는 시간 (초)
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

        /// <summary>
        /// 물에 잠길 때까지 재생. 등장 연출로 이어 쓸 물속 화면(셰이더를 쓸 수 없으면 null)과 건너뛰었는지를 돌려줌
        /// </summary>
        public static async Task<(WaterLens Lens, bool IsSkipped)> PlayAsync(Camera targetCamera, Color waterColor,
            Action<float> setUiAlpha, CancellationToken token, bool canSkip = false)
        {
            WaterLens lens = WaterLens.Attach(targetCamera);
            float time = 0;
            float elapsed = 0;
            bool isSkipped = false;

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

                float dt = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);

                elapsed += dt;
                if (canSkip && elapsed > SurfacingIntro.SkipGuard && Input.anyKeyDown)
                {
                    isSkipped = true;
                    TransitionSound.FadeOut();
                }

                time += isSkipped ? dt * SurfacingIntro.SkipSpeed : dt;
            }

            return (lens, isSkipped);
        }
    }
}
