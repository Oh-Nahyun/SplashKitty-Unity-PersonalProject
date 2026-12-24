using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public static class UiDocumentFactory
    {
        /// <summary>
        /// 런타임 테마 Resources 경로
        /// </summary>
        private const string RuntimeThemePath = "UI/UnityDefaultRuntimeTheme";

        /// <summary>
        /// 글자 설정 Resources 경로. 주아에 없는 글자(·)를 가져올 보조 폰트가 지정돼 있음
        /// </summary>
        private const string TextSettingsPath = "UI/RuntimeTextSettings";

        /// <summary>
        /// 패널 가로 세로 맞춤 비율
        /// </summary>
        private const float PanelMatch = 0.5f;

        /// <summary>
        /// 패널 기준 해상도
        /// </summary>
        private static readonly Vector2Int PanelReferenceResolution = new(1920, 1080);

        /// <summary>
        /// 화면 전체를 덮는 UI 문서를 만들고 최상위 요소를 돌려줌
        /// </summary>
        public static VisualElement Create(Transform parent, string name, PanelSettings panelSettings,
            VisualTreeAsset layout, StyleFontDefinition font)
        {
            GameObject documentObject = new(name);

            documentObject.SetActive(false);
            documentObject.transform.SetParent(parent, false);
            UIDocument document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings != null ? panelSettings : CreatePanelSettings();
            document.visualTreeAsset = layout;
            documentObject.SetActive(true);

            VisualElement root = document.rootVisualElement;

            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;
            root.style.unityFontDefinition = font;
            return root;
        }

        private static PanelSettings CreatePanelSettings()
        {
            PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();

            settings.name = "Runtime PanelSettings";
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = PanelReferenceResolution;
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = PanelMatch;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>(RuntimeThemePath);
            settings.textSettings = Resources.Load<PanelTextSettings>(TextSettingsPath);
            return settings;
        }
    }
}
