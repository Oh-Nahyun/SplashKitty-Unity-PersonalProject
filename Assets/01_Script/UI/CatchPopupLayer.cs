using System;
using SplashKitty.Core;
using SplashKitty.InGame;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public class CatchPopupLayer
    {
        /// <summary>
        /// 문구 라벨 풀 크기
        /// </summary>
        private const int LabelPoolSize = 24;

        /// <summary>
        /// 동전 풀 크기
        /// </summary>
        private const int CoinPoolSize = 48;

        /// <summary>
        /// 문구 표시 시간 (초)
        /// </summary>
        private const float LabelDuration = 1.1f;

        /// <summary>
        /// 문구가 떠오르는 높이 (px)
        /// </summary>
        private const float LabelRise = 60f;

        /// <summary>
        /// 문구가 사라지기 시작하는 진행 비율
        /// </summary>
        private const float LabelFadeStart = 0.65f;

        /// <summary>
        /// 문구가 가장 커지는 진행 비율
        /// </summary>
        private const float LabelPopPeak = 0.12f;

        /// <summary>
        /// 문구가 원래 크기로 돌아오는 진행 구간 길이
        /// </summary>
        private const float LabelPopSettle = 0.15f;

        /// <summary>
        /// 문구 시작 크기 비율
        /// </summary>
        private const float LabelStartScale = 0.6f;

        /// <summary>
        /// 문구 최대 크기 비율
        /// </summary>
        private const float LabelPeakScale = 1.15f;

        /// <summary>
        /// 동전이 튀어 오르는 시간 (초)
        /// </summary>
        private const float CoinPopTime = 0.22f;

        /// <summary>
        /// 동전이 코인 칸으로 날아가는 시간 (초)
        /// </summary>
        private const float CoinFlyTime = 0.5f;

        /// <summary>
        /// 동전 사이 출발 지연 간격 (초)
        /// </summary>
        private const float CoinLaunchInterval = 0.03f;

        /// <summary>
        /// 동전 출발 위치 흩어짐 반경 (px)
        /// </summary>
        private const float CoinStartSpread = 20f;

        /// <summary>
        /// 동전 최고점 좌우 흩어짐 (px)
        /// </summary>
        private const float CoinPeakSpreadX = 70f;

        /// <summary>
        /// 동전 최고점 최소 높이 (px)
        /// </summary>
        private const float CoinPeakMinRise = 60f;

        /// <summary>
        /// 동전 최고점 추가 무작위 높이 (px)
        /// </summary>
        private const float CoinPeakRandomRise = 70f;

        /// <summary>
        /// 코인 칸 도착 때 동전 크기 비율
        /// </summary>
        private const float CoinArriveScale = 0.7f;

        /// <summary>
        /// 포획 동전 기본 개수
        /// </summary>
        private const int CoinBaseCount = 2;

        /// <summary>
        /// 물고기 한 마리당 추가 동전 개수
        /// </summary>
        private const int CoinsPerFish = 2;

        /// <summary>
        /// 포획 한 번의 최대 동전 개수
        /// </summary>
        private const int MaxCoinsPerCatch = 10;

        /// <summary>
        /// 연속 문구와 본 문구 사이 간격 (px)
        /// </summary>
        private const float ComboLineOffset = 40f;

        /// <summary>
        /// 문구 위치를 올리는 월드 높이
        /// </summary>
        private const float TextWorldLift = 0.9f;

        /// <summary>
        /// 문구 라벨 USS 클래스
        /// </summary>
        private const string PopupClass = "catch-popup";

        /// <summary>
        /// 도우미 포획 문구 USS 클래스
        /// </summary>
        private const string SmallClass = "catch-popup--small";

        /// <summary>
        /// 공명 문구 USS 클래스
        /// </summary>
        private const string EchoClass = "catch-popup--echo";

        /// <summary>
        /// 연속 보너스 문구 USS 클래스
        /// </summary>
        private const string ComboClass = "catch-popup--combo";

        /// <summary>
        /// 날아가는 동전 USS 클래스
        /// </summary>
        private const string FlyCoinClass = "fly-coin";

        /// <summary>
        /// 문구 변형 USS 클래스 목록
        /// </summary>
        private static readonly string[] VariantClasses = { SmallClass, EchoClass, ComboClass };

        /// <summary>
        /// 문구 라벨 풀
        /// </summary>
        private readonly Popup[] _labels = new Popup[LabelPoolSize];

        /// <summary>
        /// 동전 풀
        /// </summary>
        private readonly Coin[] _coins = new Coin[CoinPoolSize];

        /// <summary>
        /// 문구와 동전을 담는 층
        /// </summary>
        private readonly VisualElement _layer;

        /// <summary>
        /// 동전이 날아갈 코인 칸
        /// </summary>
        private readonly VisualElement _coinTarget;

        /// <summary>
        /// 월드 좌표를 패널 좌표로 바꿀 카메라
        /// </summary>
        private readonly Camera _camera;

        /// <summary>
        /// 동전이 코인 칸에 도착했을 때 부를 함수
        /// </summary>
        private readonly Action _onCoinArrived;

        /// <summary>
        /// 다음에 쓸 문구 라벨 번호
        /// </summary>
        private int _nextLabel;

        /// <summary>
        /// 다음에 쓸 동전 번호
        /// </summary>
        private int _nextCoin;

        public CatchPopupLayer(VisualElement layer, Camera camera, VisualElement coinTarget, Sprite coinSprite,
            Action onCoinArrived)
        {
            _layer = layer;
            _camera = camera;
            _coinTarget = coinTarget;
            _onCoinArrived = onCoinArrived;

            CreateLabelPool();
            CreateCoinPool(coinSprite);
        }

        private void CreateLabelPool()
        {
            for (int i = 0; i < LabelPoolSize; i++)
            {
                Label label = new() { pickingMode = PickingMode.Ignore };

                label.AddToClassList(PopupClass);
                label.style.display = DisplayStyle.None;
                _layer.Add(label);
                _labels[i] = new Popup { Label = label };
            }
        }

        private void CreateCoinPool(Sprite coinSprite)
        {
            for (int i = 0; i < CoinPoolSize; i++)
            {
                VisualElement coin = new() { pickingMode = PickingMode.Ignore };

                coin.AddToClassList(FlyCoinClass);
                if (coinSprite != null)
                {
                    coin.style.backgroundImage = new StyleBackground(coinSprite);
                }

                coin.style.display = DisplayStyle.None;
                _layer.Add(coin);
                _coins[i] = new Coin { Element = coin };
            }
        }

        public void Show(CatchBatch batch)
        {
            if (_layer.panel == null) return;

            Vector2 textOrigin = ToPanel(batch.Position + Vector3.up * TextWorldLift);

            ShowCatchLabel(batch, textOrigin);
            ShowComboLabel(batch, textOrigin);
            LaunchCoins(batch);
        }

        private void ShowCatchLabel(CatchBatch batch, Vector2 textOrigin)
        {
            string value = BigNumberFormatter.Format(batch.Value);

            switch (batch.Kind)
            {
                case CatchKind.Helper:
                    ShowLabel(textOrigin, "+" + value, SmallClass);
                    break;
                case CatchKind.Echo:
                case CatchKind.AutoEcho:
                    ShowLabel(textOrigin, $"공명! +{value}", EchoClass);
                    break;
                default:
                    ShowLabel(textOrigin, $"{batch.Count}마리! +{value}", null);
                    break;
            }
        }

        private void ShowComboLabel(CatchBatch batch, Vector2 textOrigin)
        {
            if (batch.ComboBonus <= 0) return;

            Vector2 comboOrigin = textOrigin + new Vector2(0f, ComboLineOffset);
            string text = $"{batch.Combo}연속! +{BigNumberFormatter.Format(batch.ComboBonus)}";

            ShowLabel(comboOrigin, text, ComboClass);
        }

        private void ShowLabel(Vector2 origin, string text, string variantClass)
        {
            Popup popup = _labels[_nextLabel];

            _nextLabel = (_nextLabel + 1) % LabelPoolSize;
            popup.Origin = origin;
            popup.Age = 0f;
            popup.IsActive = true;
            popup.Label.text = text;
            foreach (string variant in VariantClasses)
            {
                popup.Label.EnableInClassList(variant, variant == variantClass);
            }

            popup.Label.style.display = DisplayStyle.Flex;
            popup.Label.BringToFront();
            PlaceLabel(popup, 0f);
        }

        private void LaunchCoins(CatchBatch batch)
        {
            Vector2 origin = ToPanel(batch.Position);
            int coinCount = batch.Kind == CatchKind.Helper
                ? 1
                : Mathf.Min(CoinBaseCount + batch.Count * CoinsPerFish, MaxCoinsPerCatch);

            for (int i = 0; i < coinCount; i++)
            {
                LaunchCoin(origin, i * CoinLaunchInterval);
            }
        }

        private void LaunchCoin(Vector2 origin, float delay)
        {
            Coin coin = _coins[_nextCoin];
            Vector2 spread = UnityEngine.Random.insideUnitCircle;
            float peakRise = CoinPeakMinRise + UnityEngine.Random.value * CoinPeakRandomRise;

            _nextCoin = (_nextCoin + 1) % CoinPoolSize;
            coin.Start = origin + spread * CoinStartSpread;
            coin.Peak = origin + new Vector2(spread.x * CoinPeakSpreadX, -peakRise);
            coin.Age = 0f;
            coin.Delay = delay;
            coin.IsActive = true;
            coin.Element.style.scale = new Scale(Vector3.one);
            coin.Element.style.left = coin.Start.x;
            coin.Element.style.top = coin.Start.y;
            coin.Element.style.display = DisplayStyle.None;
        }

        private Vector2 ToPanel(Vector3 world) =>
            RuntimePanelUtils.CameraTransformWorldToPanel(_layer.panel, world, _camera);

        public void Tick(float deltaTime)
        {
            TickLabels(deltaTime);
            TickCoins(deltaTime);
        }

        private void TickLabels(float deltaTime)
        {
            foreach (Popup popup in _labels)
            {
                if (!popup.IsActive) continue;

                popup.Age += deltaTime;
                float t = popup.Age / LabelDuration;

                if (t >= 1f)
                {
                    popup.IsActive = false;
                    popup.Label.style.display = DisplayStyle.None;
                    continue;
                }

                PlaceLabel(popup, t);
            }
        }

        private static void PlaceLabel(Popup popup, float t)
        {
            float eased = EaseOutQuad(t);
            Label label = popup.Label;

            label.style.left = popup.Origin.x;
            label.style.top = popup.Origin.y - LabelRise * eased;
            label.style.opacity = t < LabelFadeStart ? 1f : 1f - (t - LabelFadeStart) / (1f - LabelFadeStart);
            label.style.scale = new Scale(Vector3.one * LabelPopScale(t));
        }

        private static float LabelPopScale(float t)
        {
            if (t < LabelPopPeak) return Mathf.Lerp(LabelStartScale, LabelPeakScale, t / LabelPopPeak);

            return Mathf.Lerp(LabelPeakScale, 1f, Mathf.Clamp01((t - LabelPopPeak) / LabelPopSettle));
        }

        private void TickCoins(float deltaTime)
        {
            Vector2 target = CoinTargetPosition();

            foreach (Coin coin in _coins)
            {
                if (!coin.IsActive) continue;

                coin.Age += deltaTime;
                float flightTime = coin.Age - coin.Delay;
                if (flightTime < 0f) continue;

                coin.Element.style.display = DisplayStyle.Flex;
                if (HasArrived(flightTime))
                {
                    ArriveCoin(coin);
                    continue;
                }

                MoveCoin(coin, flightTime, target);
            }
        }

        private Vector2 CoinTargetPosition()
        {
            if (_coinTarget == null) return Vector2.zero;

            return _layer.WorldToLocal(_coinTarget.worldBound.center);
        }

        private static bool HasArrived(float flightTime) =>
            flightTime >= CoinPopTime && FlyProgress(flightTime) >= 1f;

        private static float FlyProgress(float flightTime) => (flightTime - CoinPopTime) / CoinFlyTime;

        private static void MoveCoin(Coin coin, float flightTime, Vector2 target)
        {
            Vector2 position;

            if (flightTime < CoinPopTime)
            {
                position = Vector2.Lerp(coin.Start, coin.Peak, EaseOutQuad(flightTime / CoinPopTime));
            }
            else
            {
                float t = FlyProgress(flightTime);

                position = Vector2.Lerp(coin.Peak, target, t * t);
                coin.Element.style.scale = new Scale(Vector3.one * Mathf.Lerp(1f, CoinArriveScale, t));
            }

            coin.Element.style.left = position.x;
            coin.Element.style.top = position.y;
        }

        private void ArriveCoin(Coin coin)
        {
            coin.IsActive = false;
            coin.Element.style.display = DisplayStyle.None;
            _onCoinArrived?.Invoke();
        }

        private static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

        private class Popup
        {
            /// <summary>
            /// 문구 라벨
            /// </summary>
            public Label Label;

            /// <summary>
            /// 문구 시작 위치
            /// </summary>
            public Vector2 Origin;

            /// <summary>
            /// 표시 뒤 지난 시간 (초)
            /// </summary>
            public float Age;

            /// <summary>
            /// 표시 중 여부
            /// </summary>
            public bool IsActive;
        }

        private class Coin
        {
            /// <summary>
            /// 동전 요소
            /// </summary>
            public VisualElement Element;

            /// <summary>
            /// 출발 위치
            /// </summary>
            public Vector2 Start;

            /// <summary>
            /// 튀어 오른 최고점
            /// </summary>
            public Vector2 Peak;

            /// <summary>
            /// 발사 뒤 지난 시간 (초)
            /// </summary>
            public float Age;

            /// <summary>
            /// 출발 지연 시간 (초)
            /// </summary>
            public float Delay;

            /// <summary>
            /// 날아가는 중 여부
            /// </summary>
            public bool IsActive;
        }
    }
}
