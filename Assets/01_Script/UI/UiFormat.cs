using System.Globalization;
using SplashKitty.Core;

namespace SplashKitty.UI
{
    public static class UiFormat
    {
        /// <summary>
        /// 소수 표기를 쓰는 효과 수치 상한
        /// </summary>
        private const double SmallEffectLimit = 1000d;

        public static string Effect(double value) =>
            value < SmallEffectLimit ? value.ToString("0.#", CultureInfo.InvariantCulture) : BigNumberFormatter.Format(value);

        public static string Coins(double value) => BigNumberFormatter.Format(value);
    }
}
