using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    /// <summary>
    /// 게임을 끌 때 작별 인사를 보여준 뒤 화면을 어둡게 덮음
    /// </summary>
    public class FarewellView : MonoBehaviour
    {
        /// <summary>
        /// 화면 레이아웃 Resources 경로
        /// </summary>
        private const string LayoutPath = "UI/Farewell";

        /// <summary>
        /// 인사가 나타나는 시간 (초)
        /// </summary>
        private const float FadeInTime = .3f;

        /// <summary>
        /// 화면이 어두워지기 시작하는 시각 (초)
        /// </summary>
        private const float DarkenStart = 1.3f;

        /// <summary>
        /// 화면이 다 어두워지는 시각 (초)
        /// </summary>
        private const float DarkenEnd = 1.8f;

        /// <summary>
        /// 인사가 떠오르는 거리 (px)
        /// </summary>
        private const float RiseDistance = 36f;

        /// <summary>
        /// 화면이 다 어두워질 때까지 재생. 아무 키나 누르면 바로 어두워짐
        /// </summary>
        public async Task PlayAsync(PanelSettings panelSettings, Sprite cat, CancellationToken token)
        {
            VisualElement root = UiDocumentFactory.Create(transform, "Farewell Document", panelSettings,
                Resources.Load<VisualTreeAsset>(LayoutPath), StyleKeyword.Null);
            VisualElement content = root.Q("farewell-content");
            float time = 0f;

            root.Q("farewell-cat").style.backgroundImage = cat != null ? new StyleBackground(cat) : new StyleBackground();
            while (time < DarkenEnd)
            {
                float shown = Mathf.SmoothStep(0f, 1f, time / FadeInTime);
                float darkness = Mathf.InverseLerp(DarkenStart, DarkenEnd, time);

                content.style.opacity = shown * (1f - darkness);
                content.style.translate = new Translate(0, (1f - shown) * RiseDistance);
                root.style.backgroundColor = new Color(0f, 0f, 0f, darkness);
                await Awaitable.NextFrameAsync(token);

                time += Time.unscaledDeltaTime;
                if (!Input.anyKeyDown) continue;

                time = Mathf.Max(time, DarkenStart);
                TransitionSound.FadeOut();
            }

            content.style.opacity = 0f;
            root.style.backgroundColor = Color.black;
            await Awaitable.NextFrameAsync(token);
        }
    }
}
