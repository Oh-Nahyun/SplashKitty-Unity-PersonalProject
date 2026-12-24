using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public static class UiFont
    {
        /// <summary>
        /// 화면에 쓸 글꼴. 따로 지정하지 않으면 런타임 테마에 지정한 내장 폰트(주아)를 물려받음
        /// </summary>
        public static StyleFontDefinition Resolve(Font overrideFont)
        {
            return overrideFont != null
                ? new StyleFontDefinition(FontDefinition.FromFont(overrideFont))
                : new StyleFontDefinition(StyleKeyword.Null);
        }
    }
}
