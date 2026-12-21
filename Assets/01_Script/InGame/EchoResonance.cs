using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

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
        /// 물보라 효과
        /// </summary>
        private SplashEffects _splashes;

        /// <summary>
        /// 메인 고양이
        /// </summary>
        private MainCatMotion _cat;

        /// <summary>
        /// 파동 1회에 필요한 찰박 수
        /// </summary>
        private int _chargeRequired;

        /// <summary>
        /// 충전 완료 후 파동까지 지연 시간 (초)
        /// </summary>
        private float _delay;

        /// <summary>
        /// 앞발 반경 대비 기본 파동 반경 배수
        /// </summary>
        private float _baseRadius;

        /// <summary>
        /// 현재 충전된 찰박 수
        /// </summary>
        private int _charge;

        /// <summary>
        /// 0에서 1 사이 충전 진행도, 잠겨 있으면 0
        /// </summary>
        public float Charge01 => IsUnlocked ? _charge / (float)_chargeRequired : 0f;

        /// <summary>
        /// 메아리 발을 1레벨 이상 올렸는지 여부
        /// </summary>
        private bool IsUnlocked =>
            _context != null && _context.Upgrades.GetEffect(UpgradeEffectType.EchoRadius) > 0d;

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
                Burst(pending.Position, pending.Radius);
            }
        }

        public void Initialize(GameContext context, FishSpawner spawner, CatchService catchService,
            SplashEffects splashes, MainCatMotion cat)
        {
            _context = context;
            _spawner = spawner;
            _catchService = catchService;
            _splashes = splashes;
            _cat = cat;
            _chargeRequired = Mathf.Max(1, (int)context.Tables.GetConst(GameConstKeys.EchoChargeRequired, 3));
            _delay = (float)context.Tables.GetConst(GameConstKeys.EchoDelay, 0.35);
            _baseRadius = (float)context.Tables.GetConst(GameConstKeys.EchoBaseRadius, 1.6);
        }

        public void OnPawSplash(Vector2 position, float pawRadius)
        {
            if (!IsUnlocked) return;

            _charge++;
            if (_charge < _chargeRequired) return;

            _charge = 0;
            if (_pending.Count >= MaxPending) return;

            ScheduleBurst(position, pawRadius);
        }

        private void ScheduleBurst(Vector2 position, float pawRadius)
        {
            float bonus = (float)(_context.Upgrades.GetEffect(UpgradeEffectType.EchoRadius) / 100d);

            _pending.Add(new PendingBurst
            {
                Position = position,
                Radius = pawRadius * _baseRadius * (1f + bonus),
                Timer = _delay,
            });
        }

        private void Burst(Vector2 position, float radius)
        {
            _splashes.PlayEchoWave(position, radius);

            _spawner.FindCatchablesInRadius(position, radius, _hits);
            if (_hits.Count == 0) return;

            if (_catchService.CatchAll(_hits, _cat.transform, position, CatchKind.Echo) > 0)
            {
                _cat.PlayCatch();
            }
        }
    }
}
