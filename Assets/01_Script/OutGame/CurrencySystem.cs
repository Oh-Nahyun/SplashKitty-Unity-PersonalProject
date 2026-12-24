using System;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public class CurrencySystem
    {
        /// <summary>
        /// 가격 비교에서 눈감아 주는 소수 계산 오차 비율 (50이 49.99…9로 저장돼도 살 수 있게)
        /// </summary>
        private const double PriceTolerance = 1e-7;

        /// <summary>
        /// 유저 저장 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 코인 변경 이벤트
        /// </summary>
        public event Action Changed;

        /// <summary>
        /// 보유 코인
        /// </summary>
        public double Coins => _data.coins;

        public CurrencySystem(UserData data)
        {
            _data = data;
        }

        public void Add(double amount)
        {
            if (amount <= 0) return;

            _data.coins += amount;
            _data.runTotalCoins += amount;
            Changed?.Invoke();
        }

        public bool CanAfford(double amount) => _data.coins >= amount * (1 - PriceTolerance);

        public bool TrySpend(double amount)
        {
            if (amount < 0 || !CanAfford(amount)) return false;

            _data.coins = Math.Max(0, _data.coins - amount);
            Changed?.Invoke();
            return true;
        }
    }
}
