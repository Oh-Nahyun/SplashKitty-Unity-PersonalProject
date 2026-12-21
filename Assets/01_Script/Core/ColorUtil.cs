using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.Core
{
    public static class ColorUtil
    {
        /// <summary>
        /// 헥스 문자열별 파싱한 색상 캐시
        /// </summary>
        private static readonly Dictionary<string, Color> Cache = new();

        public static Color Parse(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (Cache.TryGetValue(hex, out Color cached)) return cached;

            Color color = ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : Color.white;

            Cache[hex] = color;
            return color;
        }

        public static Color WithAlpha(this Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
