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

        /// <summary>
        /// 보유 코인
        /// </summary>
        public static string Coins(double value) => BigNumberFormatter.FormatDown(value);

        /// <summary>
        /// 가격 (보유 코인과 같아 보이면 반드시 살 수 있도록 올려서 표기)
        /// </summary>
        public static string Price(double value) => BigNumberFormatter.FormatUp(value);
    }
}
