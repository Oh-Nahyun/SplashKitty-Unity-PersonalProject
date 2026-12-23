using System;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class FeverTime : MonoBehaviour
    {
        /// <summary>
        /// 게이지를 채우는 데 필요한 포획 수 기본값
        /// </summary>
        private const double DefaultGaugeCatches = 30;

        /// <summary>
        /// 피버 타임 지속 시간 기본값 (초)
        /// </summary>
        private const double DefaultDuration = 10;

        /// <summary>
        /// 피버 타임 포획 가치 배율 기본값
        /// </summary>
        private const double DefaultValueMultiplier = 2;

        /// <summary>
        /// 피버 타임 앞발 타격 시간 배율 기본값
        /// </summary>
        private const double DefaultStrikeTimeScale = .7;

        /// <summary>
        /// 피버 타임 다음 타격까지 대기 시간 기본값 (초)
        /// </summary>
        private const double DefaultStrikeCooldown = .03;

        /// <summary>
        /// 게이지를 채우는 데 필요한 포획 수
        /// </summary>
        private float _gaugeCatches;

        /// <summary>
        /// 피버 타임 지속 시간 (초)
        /// </summary>
        private float _duration;

        /// <summary>
        /// 피버 타임 포획 가치 배율
        /// </summary>
        private double _valueMultiplier;

        /// <summary>
        /// 피버 타임 앞발 타격 시간 배율
        /// </summary>
        private float _strikeTimeScale;

        /// <summary>
        /// 피버 타임 다음 타격까지 대기 시간 (초)
        /// </summary>
        private float _strikeCooldown;

        /// <summary>
        /// 0에서 1 사이 충전량
        /// </summary>
        private float _gauge;

        /// <summary>
        /// 피버 타임 남은 시간 (초)
        /// </summary>
        private float _remaining;

        /// <summary>
        /// 피버 타임이 시작될 때 알리는 이벤트
        /// </summary>
        public event Action Started;

        /// <summary>
        /// 피버 타임이 끝날 때 알리는 이벤트
        /// </summary>
        public event Action Ended;

        /// <summary>
        /// 피버 타임 진행 여부
        /// </summary>
        public bool IsActive => _remaining > 0f;

        /// <summary>
        /// 충전 중이면 충전량, 피버 중이면 남은 시간 비율
        /// </summary>
        public float Gauge01 => IsActive ? _remaining / _duration : _gauge;

        /// <summary>
        /// 피버 타임까지 더 잡아야 하는 물고기 수
        /// </summary>
        public int CatchesLeft => Mathf.Max(0, Mathf.RoundToInt((1f - _gauge) * _gaugeCatches));

        /// <summary>
        /// 피버 타임 지속 시간 (초)
        /// </summary>
        public float Duration => _duration;

        /// <summary>
        /// 현재 포획 가치 배율
        /// </summary>
        public double ValueMultiplier => IsActive ? _valueMultiplier : 1d;

        /// <summary>
        /// 피버 타임 앞발 타격 시간 배율
        /// </summary>
        public float StrikeTimeScale => _strikeTimeScale;

        /// <summary>
        /// 피버 타임 다음 타격까지 대기 시간 (초)
        /// </summary>
        public float StrikeCooldown => _strikeCooldown;

        private void Update()
        {
            if (!IsActive) return;

            _remaining -= Time.deltaTime;
            if (_remaining > 0f) return;

            _remaining = 0f;
            _gauge = 0f;
            Ended?.Invoke();
        }

        public void Initialize(GameTables tables)
        {
            _gaugeCatches = Mathf.Max(1f, (float)tables.GetConst(GameConstKeys.FeverGaugeCatches, DefaultGaugeCatches));
            _duration = Mathf.Max(1f, (float)tables.GetConst(GameConstKeys.FeverDuration, DefaultDuration));
            _valueMultiplier = tables.GetConst(GameConstKeys.FeverValueMultiplier, DefaultValueMultiplier);
            _strikeTimeScale = Mathf.Clamp((float)tables.GetConst(GameConstKeys.FeverStrikeTimeScale, DefaultStrikeTimeScale), .1f, 1f);
            _strikeCooldown = Mathf.Max(0f, (float)tables.GetConst(GameConstKeys.FeverStrikeCooldown, DefaultStrikeCooldown));
        }

        public void AddCatches(int count)
        {
            if (IsActive || count <= 0) return;

            _gauge = Mathf.Min(1f, _gauge + count / _gaugeCatches);
            if (_gauge < 1f) return;

            _remaining = _duration;
            Started?.Invoke();
        }
    }
}
