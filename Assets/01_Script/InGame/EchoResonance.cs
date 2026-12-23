using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SplashKitty.InGame
{
    public class EchoResonance : MonoBehaviour
    {
        private struct PendingBurst
        {
            /// <summary>
            /// 파동이 터질 월드 위치
            /// </summary>
            public Vector2 Position;

            /// <summary>
            /// 파동 반경 (유닛)
            /// </summary>
            public float Radius;

            /// <summary>
            /// 터질 때까지 남은 시간 (초)
            /// </summary>
            public float Timer;

            /// <summary>
            /// 파동을 일으킨 찰박에 따른 포획 주체
            /// </summary>
            public CatchKind Kind;
        }

        /// <summary>
        /// 동시에 기다릴 수 있는 최대 파동 수
        /// </summary>
        private const int MaxPending = 4;

        /// <summary>
        /// 파동 범위 안 물고기 목록
        /// </summary>
        private readonly List<FishActor> _hits = new(32);

        /// <summary>
        /// 터지기를 기다리는 파동 목록
        /// </summary>
        private readonly List<PendingBurst> _pending = new(MaxPending);

        /// <summary>
        /// 게임 시스템 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 물고기 생성기
        /// </summary>
        private FishSpawner _spawner;

        /// <summary>
        /// 포획 처리기
        /// </summary>
        private CatchService _catchService;

        /// <summary>
        /// 공명 효과
        /// </summary>
        private EchoWave _wave;

        /// <summary>
        /// 메인 고양이
        /// </summary>
        private MainCatMotion _cat;

        /// <summary>
        /// 파동 1회에 필요한 직접 찰박 수
        /// </summary>
        private int _chargeRequired;

        /// <summary>
        /// 충전 완료 후 파동까지 지연 시간 (초)
        /// </summary>
        private float _delay;

        /// <summary>
        /// 앞발 반경 대비 파동 반경 배수
        /// </summary>
        private float _radius;

        /// <summary>
        /// 현재 충전된 직접 찰박 수
        /// </summary>
        private int _charge;

        /// <summary>
        /// 파동이 터질 때 알리는 이벤트
        /// </summary>
        public event Action<CatchKind> Resonated;

        /// <summary>
        /// 자동 찰박이 파동을 일으킬 확률 (0 ~ 1)
        /// </summary>
        private float AutoChance =>
            _context == null ? 0f : (float)(_context.Upgrades.GetEffect(UpgradeEffectType.EchoChance) / 100d);

        /// <summary>
        /// 메아리 발을 1레벨 이상 올렸는지 여부
        /// </summary>
        private bool IsUnlocked => AutoChance > 0f;

        private void Update()
        {
            if (_pending.Count == 0) return;

            float dt = Time.deltaTime;

            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                PendingBurst pending = _pending[i];

                pending.Timer -= dt;
                if (pending.Timer > 0f)
                {
                    _pending[i] = pending;
                    continue;
                }

                _pending.RemoveAt(i);
                Burst(pending);
            }
        }

        public void Initialize(GameContext context, FishSpawner spawner, CatchService catchService,
            MainCatMotion cat)
        {
            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _wave = gameObject.AddComponent<EchoWave>();
            _cat = cat;
            _chargeRequired = Mathf.Max(1, (int)context.Tables.GetConst(GameConstKeys.EchoChargeRequired, 3));
            _delay = (float)context.Tables.GetConst(GameConstKeys.EchoDelay, 0.35);
            _radius = (float)context.Tables.GetConst(GameConstKeys.EchoRadius, 2);
        }

        public void OnPawSplash(Vector2 position, float pawRadius)
        {
            if (!IsUnlocked) return;

            _charge++;
            if (_charge < _chargeRequired) return;

            _charge = 0;
            ScheduleBurst(position, pawRadius, CatchKind.Echo);
        }

        public void OnAutoSplash(Vector2 position, float pawRadius)
        {
            if (Random.value >= AutoChance) return;

            ScheduleBurst(position, pawRadius, CatchKind.AutoEcho);
        }

        private void ScheduleBurst(Vector2 position, float pawRadius, CatchKind kind)
        {
            if (_pending.Count >= MaxPending) return;

            _pending.Add(new PendingBurst
            {
                Position = position,
                Radius = pawRadius * _radius,
                Timer = _delay,
                Kind = kind,
            });
        }

        private void Burst(PendingBurst burst)
        {
            _wave.Play(burst.Position, burst.Radius);
            Resonated?.Invoke(burst.Kind);

            _spawner.FindCatchablesInRadius(burst.Position, burst.Radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, _cat.transform, burst.Position, burst.Kind) > 0)
            {
                _cat.PlayCatch();
            }
        }
    }
}
