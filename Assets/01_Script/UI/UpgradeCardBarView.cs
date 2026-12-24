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
        /// 효과 설명 한 줄 최대 폭 (한글 글자 수 기준)
        /// </summary>
        private const float DescLineWidth = 14.5f;

        /// <summary>
        /// 한글 대비 숫자, 기호, 공백 글자 폭 비율
        /// </summary>
        private const float NarrowGlyphWidth = 0.55f;

        /// <summary>
        /// 폭을 한 글자로 세는 첫 한글 음절
        /// </summary>
        private const char FirstHangul = '\uAC00';

        /// <summary>
        /// 효과 설명에서 수치 앞에 붙는 기호
        /// </summary>
        private const char StatSign = '+';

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
        /// 카드 목록
        /// </summary>
        private readonly List<CardView> _cards = new();

        /// <summary>
        /// 돌파 조건 문구 조립용 버퍼
        /// </summary>
        private readonly StringBuilder _builder = new();

        public UpgradeCardBarView(ScrollView container, GameContext context, ArtCatalog art, Action<string> showMessage)
        {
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
                    if (upgrades.TryLevelUp(row))
                    {
                        SfxPlayer.PlayUi(SfxPlayer.Buy);
                    }
                    else
                    {
                        SfxPlayer.PlayUi(SfxPlayer.Denied);
                        _showMessage("코인이 부족하다냥...");
                    }
                    break;

                case UpgradeStatus.NeedBreakthrough:
                    TryBreakthroughWithMessage(upgrades, row);
                    break;

                default:
                    SfxPlayer.PlayUi(SfxPlayer.Toast);
                    _showMessage($"{row.name}은(는) 이미 최고 레벨이다냥!");
                    break;
            }
        }

        private void TryBreakthroughWithMessage(UpgradeSystem upgrades, UpgradeRow row)
        {
            if (upgrades.TryBreakthrough(row))
            {
                SfxPlayer.PlayUi(SfxPlayer.Breakthrough);
                _showMessage($"{row.name} {upgrades.GetTier(row.id)}단계 돌파 성공이다냥!");
                return;
            }

            SfxPlayer.PlayUi(SfxPlayer.Denied);
            _showMessage(BuildRequirement(upgrades.GetNextTier(row), upgrades.GetBreakthroughBlockers(row)));
        }

        private string BuildRequirement(UpgradeTierRow next, BreakthroughBlocker blockers)
        {
            if (next == null) return "더 이상 돌파할 수 없다냥";

            _builder.Clear();
            _builder.Append(next.tier).Append("단계 돌파 조건");

            int headerLength = _builder.Length;

            if ((blockers & BreakthroughBlocker.Material) != 0)
            {
                AppendSeparator(headerLength);
                AppendMaterialRequirement(next);
            }

            if ((blockers & BreakthroughBlocker.Region) != 0)
            {
                AppendSeparator(headerLength);
                _builder.Append(_context.Tables.GetRegion(next.requiredRegionId).name).Append(" 해금");
            }

            if ((blockers & BreakthroughBlocker.Prestige) != 0)
            {
                AppendSeparator(headerLength);
                _builder.Append("환생 ").Append(next.requiredPrestige).Append("회");
            }

            if ((blockers & BreakthroughBlocker.Coins) != 0)
            {
                AppendSeparator(headerLength);
                _builder.Append("코인 부족");
            }

            return _builder.ToString();
        }

        // 첫 조건 앞에는 쌍점, 그다음 조건 앞에는 &를 붙임
        private void AppendSeparator(int headerLength) => _builder.Append(_builder.Length == headerLength ? " : " : " & ");

        private void AppendMaterialRequirement(UpgradeTierRow next)
        {
            bool isKnown = _context.Collection.IsDiscovered(next.materialFishId);
            string fishName = isKnown ? _context.Tables.GetFish(next.materialFishId).name : "???";
            int have = _context.Inventory.GetCount(next.materialFishId);

            _builder.Append(fishName).Append(' ').Append(have).Append('/').Append(next.materialCount).Append("마리");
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
            UiText.SetIfChanged(card.Description, BreakAtWord(description));
            card.Root.EnableInClassList(AffordableClass, isAffordable);
            card.Root.EnableInClassList(BreakthroughClass, status == UpgradeStatus.NeedBreakthrough);
            card.Root.EnableInClassList(MaxedClass, status == UpgradeStatus.Maxed);
        }

        private static string BreakAtWord(string text)
        {
            float total = GlyphWidth(text, text.Length);

            if (total <= DescLineWidth) return text;

            int stat = StatLabelStart(text);

            if (stat > 0 && GlyphWidth(text, stat) <= DescLineWidth) return text.Remove(stat, 1).Insert(stat, "\n");

            int split = -1;
            float bestGap = float.MaxValue;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != ' ') continue;

                float gap = Math.Abs(GlyphWidth(text, i) * 2f - total);

                if (gap < bestGap)
                {
                    bestGap = gap;
                    split = i;
                }
            }

            return split < 0 ? text : text.Remove(split, 1).Insert(split, "\n");
        }

        private static int StatLabelStart(string text)
        {
            int sign = text.IndexOf(StatSign);

            if (sign < 2) return -1;

            int labelEnd = text.LastIndexOf(' ', sign - 1);

            return labelEnd < 1 ? -1 : text.LastIndexOf(' ', labelEnd - 1);
        }

        private static float GlyphWidth(string text, int count)
        {
            float width = 0f;

            for (int i = 0; i < count; i++)
            {
                width += text[i] >= FirstHangul ? 1f : NarrowGlyphWidth;
            }

            return width;
        }

        private bool RefreshPrice(CardView card, UpgradeSystem upgrades, UpgradeStatus status)
        {
            UpgradeRow row = card.Row;

            switch (status)
            {
                case UpgradeStatus.CanLevelUp:
                {
                    double cost = upgrades.GetLevelUpCost(row);

                    SetPrice(card, UiFormat.Price(cost), true);
                    return _context.Currency.CanAfford(cost);
                }
                case UpgradeStatus.NeedBreakthrough:
                    SetPrice(card, "돌파 " + UiFormat.Price(upgrades.GetBreakthroughCost(row)), true);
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
        }
    }
}
