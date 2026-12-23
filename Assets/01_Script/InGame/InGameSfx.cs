using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 연못에서 일어난 일에 맞춰 효과음을 냄. 꺼져 있는 동안(화면 전환 연출)에는 내지 않음
    /// </summary>
    public class InGameSfx : MonoBehaviour
    {
        /// <summary>
        /// 영웅 포획 소리를 내는 등급 순위
        /// </summary>
        private const int RareRank = 4;

        /// <summary>
        /// 전설 포획 소리를 내는 최소 등급 순위
        /// </summary>
        private const int LegendRank = 5;

        /// <summary>
        /// 여러 마리 포획 소리를 내는 최소 마리 수
        /// </summary>
        private const int ManyCount = 3;

        /// <summary>
        /// 직접 잡지 않은 물고기(동료, 자동 찰박)의 포획 음량 비율
        /// </summary>
        private const float AutoCatchVolume = .45f;

        /// <summary>
        /// 직접 잡지 않은 영웅 물고기의 포획 음량 비율
        /// </summary>
        private const float AutoRareVolume = .6f;

        /// <summary>
        /// 자동 찰박이 일으킨 공명 음량 비율
        /// </summary>
        private const float AutoEchoVolume = .55f;

        /// <summary>
        /// 메인 고양이 자동 찰박 음량 비율
        /// </summary>
        private const float AutoSplashVolume = .65f;

        /// <summary>
        /// 찰박 소리의 음높이 변화 폭
        /// </summary>
        private const float SplashPitchRange = .05f;

        /// <summary>
        /// 찰박 소리 최소 간격 (초)
        /// </summary>
        private const float SplashInterval = .06f;

        /// <summary>
        /// 포획 소리 최소 간격 (초)
        /// </summary>
        private const float CatchInterval = .07f;

        /// <summary>
        /// 특별한 포획 소리 최소 간격 (초). 막히면 평소 포획 소리를 냄
        /// </summary>
        private const float SpecialInterval = .8f;

        /// <summary>
        /// 공명 소리 최소 간격 (초)
        /// </summary>
        private const float EchoInterval = .5f;

        /// <summary>
        /// 튜브 부딪힘 소리 최소 간격 (초)
        /// </summary>
        private const float BumpInterval = .25f;

        /// <summary>
        /// 튜브 부딪힘 소리의 음높이 변화 폭
        /// </summary>
        private const float BumpPitchRange = .08f;

        /// <summary>
        /// 게임 시스템 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 이번에 함께 잡은 물고기 중 가장 높은 등급 순위
        /// </summary>
        private int _bestRank;

        /// <summary>
        /// 이번에 함께 잡은 물고기 중 새로운 종이 있는지 여부
        /// </summary>
        private bool _hasNewSpecies;

        /// <summary>
        /// 이번 포획으로 도감 보너스를 달성했는지 여부
        /// </summary>
        private bool _hasBonus;

        /// <summary>
        /// 이어서 잡을수록 높아지는 포획 음 순번
        /// </summary>
        private int _catchStep;

        /// <summary>
        /// 마지막으로 낸 메인 고양이 찰박 소리 순번
        /// </summary>
        private int _lastSplash;

        /// <summary>
        /// 마지막으로 낸 동료 고양이 찰박 소리 순번
        /// </summary>
        private int _lastSmallSplash;

        /// <summary>
        /// 마지막 동료 고양이 찰박 소리 시각 (초)
        /// </summary>
        private float _smallSplashAt;

        /// <summary>
        /// 피버가 시작된 프레임
        /// </summary>
        private int _feverFrame = -1;

        public void Initialize(GameContext context, CatchService catchService, FeverTime fever, EchoResonance echo,
            MainCatMotion mainCat, HelperCats helpers)
        {
            _context = context;
            context.FishCaught += OnFishCaught;
            catchService.BatchCaught += OnBatchCaught;
            fever.Started += OnFeverStarted;
            fever.Ended += () => Play(SfxPlayer.FeverEnd);
            echo.Resonated += OnResonated;
            mainCat.Struck += (_, kind, _) => OnStruck(kind);
            mainCat.Flicked += () => Play(SfxPlayer.PawShake);
            helpers.Splashed += OnHelperSplashed;
            helpers.Bumped += OnBumped;
        }

        private bool Play(string key, float volume = 1f, float pitch = 1f, float interval = 0f) =>
            enabled && SfxPlayer.Play(key, volume, pitch, interval);

        private void OnFishCaught(CatchResult result)
        {
            _bestRank = Mathf.Max(_bestRank, result.Rarity.rank);
            _hasNewSpecies |= result.IsNewSpecies;
            _hasBonus |= ReachedBonus(result);
        }

        // 방금 잡은 한 마리로 종 보너스 단계가 오르거나 연못 도감이 완성됐는지 확인
        private bool ReachedBonus(CatchResult result)
        {
            if (result.IsNewSpecies && _context.Collection.IsRegionComplete(result.Fish.regionId)) return true;

            long count = _context.Collection.GetEntry(result.Fish.id).count;

            foreach (CollectionMilestoneRow milestone in _context.Tables.CollectionMilestones)
            {
                if (milestone.count == count) return true;
            }

            return false;
        }

        // 한 번에 여러 마리를 잡아도 가장 특별한 소리 하나만 냄
        private void OnBatchCaught(CatchBatch batch)
        {
            bool isDirect = batch.Kind is CatchKind.Paw or CatchKind.Echo;

            if (!PlaySpecial(isDirect ? 1f : AutoRareVolume) && _feverFrame != Time.frameCount) PlayCatch(batch, isDirect);
            if (_hasBonus) Play(SfxPlayer.Collection);

            _bestRank = 0;
            _hasNewSpecies = false;
            _hasBonus = false;
        }

        private bool PlaySpecial(float rareVolume)
        {
            if (_bestRank >= LegendRank) return Play(SfxPlayer.CatchLegend, interval: SpecialInterval);
            if (_hasNewSpecies) return Play(SfxPlayer.Discover, interval: SpecialInterval);
            return _bestRank == RareRank && Play(SfxPlayer.CatchRare, rareVolume, interval: SpecialInterval);
        }

        private void PlayCatch(CatchBatch batch, bool isDirect)
        {
            if (!isDirect)
            {
                Play(SfxPlayer.Catches[Random.Range(0, 3)], AutoCatchVolume, interval: CatchInterval);
                return;
            }

            // 연속이 이번 포획에서 시작됐으면 가장 낮은 음부터 다시 올라감
            _catchStep = batch.Combo <= batch.Count ? 0 : Mathf.Min(_catchStep + 1, SfxPlayer.Catches.Length - 1);
            Play(batch.Count >= ManyCount ? SfxPlayer.CoinMany : SfxPlayer.Catches[_catchStep], interval: CatchInterval);
        }

        private void OnStruck(CatchKind kind) =>
            PlaySplash(SfxPlayer.Splashes, ref _lastSplash, kind == CatchKind.Paw ? 1f : AutoSplashVolume);

        // 동료가 한꺼번에 물을 쳐도 소리가 뭉치지 않게 함
        private void OnHelperSplashed()
        {
            if (Time.time - _smallSplashAt < SplashInterval) return;

            _smallSplashAt = Time.time;
            PlaySplash(SfxPlayer.SmallSplashes, ref _lastSmallSplash, 1f);
        }

        // 같은 소리가 이어지지 않도록 직전과 다른 소리를 고름
        private void PlaySplash(string[] keys, ref int last, float volume)
        {
            last = (last + Random.Range(1, keys.Length)) % keys.Length;
            Play(keys[last], volume, 1f + Random.Range(-SplashPitchRange, SplashPitchRange));
        }

        private void OnFeverStarted()
        {
            _feverFrame = Time.frameCount;
            Play(SfxPlayer.FeverStart);
        }

        private void OnResonated(CatchKind kind) =>
            Play(SfxPlayer.Echo, kind == CatchKind.AutoEcho ? AutoEchoVolume : 1f, interval: EchoInterval);

        private void OnBumped(float power) =>
            Play(SfxPlayer.TubeBump, power, 1f + Random.Range(-BumpPitchRange, BumpPitchRange), BumpInterval);
    }
}
