using System;
using System.Globalization;

namespace SplashKitty.Core
{
    public static class BigNumberFormatter
    {
        /// <summary>
        /// 소수 첫째 자리까지 그대로 표기하는 값 상한
        /// </summary>
        private const double FractionDisplayLimit = 100d;

        /// <summary>
        /// 단위 하나의 배수
        /// </summary>
        private const double UnitStep = 1000d;

        /// <summary>
        /// 단위 하나의 자릿수
        /// </summary>
        private const double DigitsPerUnit = 3d;

        /// <summary>
        /// 다음 단위로 올려 표기하는 축약값 하한
        /// </summary>
        private const double CarryThreshold = 999.995d;

        /// <summary>
        /// 소수 둘째 자리까지 표기하는 축약값 상한
        /// </summary>
        private const double TwoDecimalLimit = 10d;

        /// <summary>
        /// 소수 첫째 자리까지 표기하는 축약값 상한
        /// </summary>
        private const double OneDecimalLimit = 100d;

        /// <summary>
        /// 알파벳 글자 수
        /// </summary>
        private const int AlphabetCount = 26;

        /// <summary>
        /// 알파벳 두 글자 접미사 이전의 기본 접미사 목록
        /// </summary>
        private static readonly string[] BaseSuffixes = { "", "K", "M", "B", "T" };

        public static string Format(double value)
        {
            if (double.IsNaN(value)) return "0";
            if (double.IsInfinity(value)) return "무한";
            if (value < 0) return "-" + Format(-value);
            if (value < FractionDisplayLimit) return value.ToString("0.#", CultureInfo.InvariantCulture);
            if (value < UnitStep) return Math.Floor(value).ToString("0", CultureInfo.InvariantCulture);

            return FormatWithSuffix(value);
        }

        private static string FormatWithSuffix(double value)
        {
            int exponent = (int)Math.Floor(Math.Log10(value) / DigitsPerUnit);
            double scaled = value / Math.Pow(UnitStep, exponent);

            if (scaled >= CarryThreshold)
            {
                exponent++;
                scaled /= UnitStep;
            }

            return scaled.ToString(GetScaledFormat(scaled), CultureInfo.InvariantCulture) + GetSuffix(exponent);
        }

        private static string GetScaledFormat(double scaled)
        {
            if (scaled < TwoDecimalLimit) return "0.00";
            if (scaled < OneDecimalLimit) return "0.0";
            return "0";
        }

        private static string GetSuffix(int exponent)
        {
            if (exponent < BaseSuffixes.Length) return BaseSuffixes[exponent];

            int letterIndex = exponent - BaseSuffixes.Length;
            char first = (char)('a' + letterIndex / AlphabetCount % AlphabetCount);
            char second = (char)('a' + letterIndex % AlphabetCount);

            return new string(new[] { first, second });
        }
    }
}
