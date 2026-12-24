using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public static class UiFont
    {
        /// <summary>
        /// OS 폰트를 찾지 못했을 때 동적 폰트 크기
        /// </summary>
        private const int FallbackFontSize = 32;

        /// <summary>
        /// 직접 만든 폰트 에셋 이름 (에디터가 만든 같은 폰트와 구분)
        /// </summary>
        private const string FontAssetName = "SplashKitty UI Font";

        /// <summary>
        /// 찾아볼 OS 한글 폰트 이름 목록
        /// </summary>
        private static readonly string[] KoreanFamilies =
        {
            "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic",
        };

        /// <summary>
        /// 화면끼리 함께 쓰는 폰트 에셋
        /// </summary>
        private static FontAsset sharedFontAsset;

        public static StyleFontDefinition Resolve(Font overrideFont)
        {
            if (overrideFont != null) return new StyleFontDefinition(FontDefinition.FromFont(overrideFont));

            if (sharedFontAsset != null) return new StyleFontDefinition(FontDefinition.FromSDFFont(sharedFontAsset));

            DestroyLeftoverFontAssets();

            foreach (string family in KoreanFamilies)
            {
                if (TryCreateOsFontAsset(family, out FontAsset fontAsset))
                {
                    KeepAlive(fontAsset);
                    sharedFontAsset = fontAsset;
                    return new StyleFontDefinition(FontDefinition.FromSDFFont(fontAsset));
                }
            }

            Debug.LogWarning("[UI] 한글 OS 폰트를 찾지 못해 기본 폰트 사용. 06_Font에 한글 폰트를 추가해 지정 필요.");
            Font fallback = Font.CreateDynamicFontFromOSFont(KoreanFamilies, FallbackFontSize);
            return new StyleFontDefinition(FontDefinition.FromFont(fallback));
        }

        private static bool TryCreateOsFontAsset(string family, out FontAsset fontAsset)
        {
            try
            {
                fontAsset = FontAsset.CreateFontAsset(family, "Regular");
            }
            catch (Exception)
            {
                fontAsset = null;
            }

            return fontAsset != null;
        }

        /// <summary>
        /// 플레이를 끝내도 폰트 텍스처가 지워지지 않게 보호.
        /// 유니티가 글자 머티리얼을 에디터 창과 함께 재사용해, 텍스처만 지워지면 장면 뷰를 그릴 때 오류 발생
        /// </summary>
        private static void KeepAlive(FontAsset fontAsset)
        {
            fontAsset.name = FontAssetName;
            fontAsset.hideFlags = HideFlags.DontSave;
            fontAsset.material.hideFlags = HideFlags.DontSave;

            // 나중에 늘어나는 텍스처는 첫 장의 설정을 따라감
            foreach (Texture2D texture in fontAsset.atlasTextures)
            {
                if (texture != null) texture.hideFlags = HideFlags.DontSave;
            }
        }

        /// <summary>
        /// 에디터에서 지난 플레이가 남긴 폰트 에셋 정리
        /// </summary>
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void DestroyLeftoverFontAssets()
        {
            foreach (FontAsset leftover in Resources.FindObjectsOfTypeAll<FontAsset>())
            {
                // 글자 텍스처와 머티리얼도 함께 지워짐
                if (leftover.name == FontAssetName) UnityEngine.Object.DestroyImmediate(leftover);
            }
        }
    }
}
