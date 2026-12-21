using System;
using SplashKitty.Data;

namespace SplashKitty.OutGame
{
    public class CurrencySystem
    {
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

        public bool CanAfford(double amount) => _data.coins >= amount;

        public bool TrySpend(double amount)
        {
            if (amount < 0 || !CanAfford(amount)) return false;

            _data.coins -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
