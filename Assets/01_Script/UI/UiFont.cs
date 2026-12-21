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
        /// 찾아볼 OS 한글 폰트 이름 목록
        /// </summary>
        private static readonly string[] KoreanFamilies =
        {
            "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic",
        };

        public static StyleFontDefinition Resolve(Font overrideFont)
        {
            if (overrideFont != null) return new StyleFontDefinition(FontDefinition.FromFont(overrideFont));

            foreach (string family in KoreanFamilies)
            {
                if (TryCreateOsFontAsset(family, out FontAsset fontAsset))
                {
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
    }
}
