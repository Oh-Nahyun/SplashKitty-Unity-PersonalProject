using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.InGame
{
    public enum CatchKind
    {
        /// <summary>
        /// 앞발 직접 찰박
        /// </summary>
        Paw,

        /// <summary>
        /// 공명 파동
        /// </summary>
        Echo,

        /// <summary>
        /// 동료 고양이
        /// </summary>
        Helper,

        /// <summary>
        /// 메인 고양이 자동 찰박
        /// </summary>
        Auto,
    }

    public readonly struct CatchBatch
    {
        /// <summary>
        /// 잡은 물고기 수
        /// </summary>
        public readonly int Count;

        /// <summary>
        /// 잡은 물고기 가치 합계
        /// </summary>
        public readonly double Value;

        /// <summary>
        /// 연속 보너스로 추가 지급한 코인
        /// </summary>
        public readonly double ComboBonus;

        /// <summary>
        /// 포획 연출 위치
        /// </summary>
        public readonly Vector3 Position;

        /// <summary>
        /// 포획 직후 연속 수
        /// </summary>
        public readonly int Combo;

        /// <summary>
        /// 포획 주체
        /// </summary>
        public readonly CatchKind Kind;

        public CatchBatch(int count, double value, double comboBonus, Vector3 position, int combo, CatchKind kind)
        {
            Count = count;
            Value = value;
            ComboBonus = comboBonus;
            Position = position;
            Combo = combo;
            Kind = kind;
        }
    }

    public class CatchService
    {
        /// <summary>
        /// 잡힌 물고기가 고양이 얼굴 위로 올라가는 높이 (유닛)
        /// </summary>
        private const float ClingLift = 0.15f;

        /// <summary>
        /// 잡힌 물고기의 최대 기울기 (deg)
        /// </summary>
        private const float MaxCatchSpinDeg = 70f;

        /// <summary>
        /// 잡힌 물고기가 매달리는 고양이 얼굴 주변 범위 (유닛)
        /// </summary>
        private static readonly Vector2 ClingRadius = new(0.8f, 0.5f);

        /// <summary>
        /// 게임 시스템 묶음
        /// </summary>
        private readonly GameContext _context;

        /// <summary>
        /// 연속이 이어지는 최대 간격 (초)
        /// </summary>
        private readonly float _comboWindow;

        /// <summary>
        /// 연속 보너스를 받기 시작하는 연속 수
        /// </summary>
        private readonly int _comboBonusMin;

        /// <summary>
        /// 연속 1회당 보너스 비율
        /// </summary>
        private readonly double _comboBonusPerStep;

        /// <summary>
        /// 연속 보너스 최대 비율
        /// </summary>
        private readonly double _comboBonusMax;

        /// <summary>
        /// 마지막으로 기록한 연속 수
        /// </summary>
        private int _combo;

        /// <summary>
        /// 마지막으로 연속을 기록한 시각 (초)
        /// </summary>
        private float _lastComboTime = float.NegativeInfinity;

        /// <summary>
        /// 물고기를 한 번 이상 잡았을 때 알리는 이벤트
        /// </summary>
        public event Action<CatchBatch> BatchCaught;

        /// <summary>
        /// 시간이 지나 끊긴 경우 0이 되는 현재 연속 수
        /// </summary>
        private int LiveCombo => Time.time - _lastComboTime <= _comboWindow ? _combo : 0;

        public CatchService(GameContext context)
        {
            GameTables tables = context.Tables;

            _context = context;
            _comboWindow = (float)tables.GetConst(GameConstKeys.ComboWindow, 1.5);
            _comboBonusMin = (int)tables.GetConst(GameConstKeys.ComboBonusMin, 5);
            _comboBonusPerStep = tables.GetConst(GameConstKeys.ComboBonusPerStep, 0.01);
            _comboBonusMax = tables.GetConst(GameConstKeys.ComboBonusMax, 1.0);
        }

        public int CatchAll(IReadOnlyList<FishActor> fishList, Transform catcher, Vector3 effectPosition,
            CatchKind kind)
        {
            int count = SendFishToCatcher(fishList, catcher, out double total);
            int combo = 0;
            double bonus = 0;

            if (count == 0) return 0;

            if (kind == CatchKind.Paw || kind == CatchKind.Echo)
            {
                combo = AdvanceCombo(count);
                bonus = PayComboBonus(total, combo);
            }

            BatchCaught?.Invoke(new CatchBatch(count, total, bonus, effectPosition, combo, kind));
            return count;
        }

        private int SendFishToCatcher(IReadOnlyList<FishActor> fishList, Transform catcher, out double total)
        {
            int count = 0;

            total = 0;
            foreach (FishActor fish in fishList)
            {
                if (fish == null || !fish.IsCatchable) continue;

                CatchResult result = _context.ResolveCatch(fish.Fish, fish.SizeIndex);
                Vector3 clingOffset = RandomClingOffset();
                float spin = UnityEngine.Random.Range(-MaxCatchSpinDeg, MaxCatchSpinDeg);

                total += result.Value;
                count++;
                fish.BeginCatch(catcher, clingOffset, spin);
            }

            return count;
        }

        private static Vector3 RandomClingOffset()
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle;

            return new Vector3(offset.x * ClingRadius.x, offset.y * ClingRadius.y + ClingLift, 0f);
        }

        private int AdvanceCombo(int caught)
        {
            _combo = LiveCombo + caught;
            _lastComboTime = Time.time;
            return _combo;
        }

        private double PayComboBonus(double value, int combo)
        {
            if (combo < _comboBonusMin) return 0;

            double bonus = value * Math.Min(combo * _comboBonusPerStep, _comboBonusMax);

            if (bonus > 0)
            {
                _context.Currency.Add(bonus);
            }

            return bonus;
        }
    }
}
