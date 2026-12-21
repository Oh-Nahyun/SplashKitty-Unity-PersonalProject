using System;
using System.Collections.Generic;
using System.Text;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public class UpgradeCardBarView
    {
        /// <summary>
        /// 카드 USS 클래스
        /// </summary>
        private const string CardClass = "upgrade-card";

        /// <summary>
        /// 구매 가능 카드 USS 클래스
        /// </summary>
        private const string AffordableClass = "upgrade-card--affordable";

        /// <summary>
        /// 돌파 필요 카드 USS 클래스
        /// </summary>
        private const string BreakthroughClass = "upgrade-card--breakthrough";

        /// <summary>
        /// 최고 레벨 카드 USS 클래스
        /// </summary>
        private const string MaxedClass = "upgrade-card--maxed";

        /// <summary>
        /// 공명 직전 충전 카드 USS 클래스
        /// </summary>
        private const string ReadyClass = "upgrade-card--ready";

        /// <summary>
        /// 공명 직전으로 보는 충전 비율
        /// </summary>
        private const float ReadyChargeThreshold = 0.66f;

        /// <summary>
        /// 충전 막대를 다시 그리는 최소 변화량
        /// </summary>
        private const float ChargeEpsilon = 0.001f;

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private readonly GameContext _context;

        /// <summary>
        /// 아이콘 스프라이트 카탈로그
        /// </summary>
        private readonly ArtCatalog _art;

        /// <summary>
        /// 알림 표시 함수
        /// </summary>
        private readonly Action<string> _showMessage;

        /// <summary>
        /// 업그레이드 효과 종류별 충전 비율 제공 함수
        /// </summary>
        private readonly Func<string, float> _chargeProvider;

        /// <summary>
        /// 카드 목록
        /// </summary>
        private readonly List<CardView> _cards = new();

        /// <summary>
        /// 돌파 조건 문구 조립용 버퍼
        /// </summary>
        private readonly StringBuilder _builder = new();

        public UpgradeCardBarView(VisualElement container, GameContext context, ArtCatalog art, Action<string> showMessage,
            Func<string, float> chargeProvider)
        {
            _chargeProvider = chargeProvider;
            _context = context;
            _art = art;
            _showMessage = showMessage;

            foreach (UpgradeRow upgrade in context.Tables.Upgrades)
            {
                container.Add(CreateCard(upgrade));
            }
        }

        private VisualElement CreateCard(UpgradeRow upgrade)
        {
            CardView card = new() { Row = upgrade, Root = new Button(() => OnClick(upgrade)) };

            card.Root.AddToClassList(CardClass);
            CreateHeader(card);
            card.Description = AddLabel(card.Root, "card-desc");
            CreatePrice(card);
            CreateChargeBarIfCharging(card);
            AddLabel(card.Root, "card-plus").text = "+";
            _cards.Add(card);
            return card.Root;
        }

        private void CreateHeader(CardView card)
        {
            VisualElement top = Child(card.Root, "card-top");
            VisualElement icon = Child(top, "card-icon");
            VisualElement text = Child(top, "card-text");

            UiSprites.Apply(icon, _art, card.Row.iconKey);
            AddLabel(text, "card-name").text = card.Row.name;
            card.Level = AddLabel(text, "card-level");
        }

        private void CreatePrice(CardView card)
        {
            VisualElement price = Child(card.Root, "card-price");

            card.PriceIcon = Child(price, "card-price-icon");
            UiSprites.Apply(card.PriceIcon, _art, ArtCatalog.Keys.CoinIcon);
            card.Price = AddLabel(price, "card-price-label");
        }

        private void CreateChargeBarIfCharging(CardView card)
        {
            if (_chargeProvider == null || _chargeProvider(card.Row.effectType) < 0f) return;

            VisualElement charge = Child(card.Root, "card-charge");

            card.ChargeFill = Child(charge, "card-charge-fill");
        }

        private static VisualElement Child(VisualElement parent, string className)
        {
            VisualElement element = new();

            IgnorePickingWithClass(element, className);
            parent.Add(element);
            return element;
        }

        private static Label AddLabel(VisualElement parent, string className)
        {
            Label label = new();

            IgnorePickingWithClass(label, className);
            parent.Add(label);
            return label;
        }

        private static void IgnorePickingWithClass(VisualElement element, string className)
        {
            element.AddToClassList(className);
            element.pickingMode = PickingMode.Ignore;
        }

        private void OnClick(UpgradeRow row)
        {
            UpgradeSystem upgrades = _context.Upgrades;

            switch (upgrades.GetStatus(row))
            {
                case UpgradeStatus.CanLevelUp:
                    if (!upgrades.TryLevelUp(row))
                    {
                        _showMessage("코인이 부족하다냥…");
                    }
                    break;

                case UpgradeStatus.NeedBreakthrough:
                    TryBreakthroughWithMessage(upgrades, row);
                    break;

                default:
                    _showMessage($"{row.name}은(는) 이미 최고 레벨이다냥!");
                    break;
            }
        }

        private void TryBreakthroughWithMessage(UpgradeSystem upgrades, UpgradeRow row)
        {
            if (upgrades.TryBreakthrough(row))
            {
                _showMessage($"{row.name} {upgrades.GetTier(row.id)}단계 돌파 성공이다냥!");
                return;
            }

            _showMessage(BuildRequirement(upgrades.GetNextTier(row), upgrades.GetBreakthroughBlockers(row)));
        }

        private string BuildRequirement(UpgradeTierRow next, BreakthroughBlocker blockers)
        {
            if (next == null) return "더 이상 돌파할 수 없다냥";

            _builder.Clear();
            _builder.Append(next.tier).Append("단계 돌파 조건 —");

            if ((blockers & BreakthroughBlocker.Material) != 0)
            {
                AppendMaterialRequirement(next);
            }

            if ((blockers & BreakthroughBlocker.Region) != 0)
            {
                _builder.Append(' ').Append(_context.Tables.GetRegion(next.requiredRegionId).name).Append(" 해금");
            }

            if ((blockers & BreakthroughBlocker.Prestige) != 0)
            {
                _builder.Append(" 환생 ").Append(next.requiredPrestige).Append("회");
            }

            if ((blockers & BreakthroughBlocker.Coins) != 0)
            {
                _builder.Append(" 코인 부족");
            }

            return _builder.ToString();
        }

        private void AppendMaterialRequirement(UpgradeTierRow next)
        {
            bool isKnown = _context.Collection.IsDiscovered(next.materialFishId);
            string fishName = isKnown ? _context.Tables.GetFish(next.materialFishId).name : "???";
            int have = _context.Inventory.GetCount(next.materialFishId);

            _builder.Append(' ').Append(fishName).Append(' ').Append(have).Append('/').Append(next.materialCount).Append("마리");
        }

        public void Refresh()
        {
            foreach (CardView card in _cards)
            {
                RefreshCard(card);
            }
        }

        private void RefreshCard(CardView card)
        {
            UpgradeSystem upgrades = _context.Upgrades;
            UpgradeRow row = card.Row;
            UpgradeStatus status = upgrades.GetStatus(row);
            string description = string.Format(row.descriptionFormat, UiFormat.Effect(upgrades.GetUpgradeEffect(row)));
            bool isAffordable = RefreshPrice(card, upgrades, status);

            UiText.SetIfChanged(card.Level, BuildLevelText(upgrades, row, status));
            UiText.SetIfChanged(card.Description, description);
            card.Root.EnableInClassList(AffordableClass, isAffordable);
            card.Root.EnableInClassList(BreakthroughClass, status == UpgradeStatus.NeedBreakthrough);
            card.Root.EnableInClassList(MaxedClass, status == UpgradeStatus.Maxed);
        }

        private bool RefreshPrice(CardView card, UpgradeSystem upgrades, UpgradeStatus status)
        {
            UpgradeRow row = card.Row;

            switch (status)
            {
                case UpgradeStatus.CanLevelUp:
                {
                    double cost = upgrades.GetLevelUpCost(row);

                    SetPrice(card, UiFormat.Coins(cost), true);
                    return _context.Currency.CanAfford(cost);
                }
                case UpgradeStatus.NeedBreakthrough:
                    SetPrice(card, "돌파 " + UiFormat.Coins(upgrades.GetBreakthroughCost(row)), true);
                    return upgrades.GetBreakthroughBlockers(row) == BreakthroughBlocker.None;
                default:
                    SetPrice(card, "MAX", false);
                    return false;
            }
        }

        private static string BuildLevelText(UpgradeSystem upgrades, UpgradeRow row, UpgradeStatus status)
        {
            int level = upgrades.GetLevel(row.id);

            if (status == UpgradeStatus.Maxed) return $"Lv. {level}";

            return $"Lv. {level}/{upgrades.GetLevelCap(row)} · {upgrades.GetTier(row.id)}단계";
        }

        private static void SetPrice(CardView card, string text, bool showCoin)
        {
            UiText.SetIfChanged(card.Price, text);
            if (card.PriceIcon.style.backgroundImage.value.sprite != null)
            {
                card.PriceIcon.style.display = showCoin ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public void RefreshCharge()
        {
            if (_chargeProvider == null) return;

            foreach (CardView card in _cards)
            {
                if (card.ChargeFill == null) continue;

                float charge = Math.Max(0f, _chargeProvider(card.Row.effectType));
                if (Math.Abs(charge - card.Charge) < ChargeEpsilon) continue;

                card.Charge = charge;
                card.ChargeFill.style.width = Length.Percent(charge * 100f);
                card.Root.EnableInClassList(ReadyClass, charge >= ReadyChargeThreshold);
            }
        }

        private class CardView
        {
            /// <summary>
            /// 업그레이드 표 행
            /// </summary>
            public UpgradeRow Row;

            /// <summary>
            /// 카드 버튼
            /// </summary>
            public Button Root;

            /// <summary>
            /// 레벨 라벨
            /// </summary>
            public Label Level;

            /// <summary>
            /// 효과 설명 라벨
            /// </summary>
            public Label Description;

            /// <summary>
            /// 가격 코인 아이콘
            /// </summary>
            public VisualElement PriceIcon;

            /// <summary>
            /// 가격 라벨
            /// </summary>
            public Label Price;

            /// <summary>
            /// 충전 막대 채움
            /// </summary>
            public VisualElement ChargeFill;

            /// <summary>
            /// 표시 중인 충전 비율
            /// </summary>
            public float Charge = -1f;
        }
    }
}
