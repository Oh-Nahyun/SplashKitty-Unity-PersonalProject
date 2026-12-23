using System.Collections.Generic;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public class CollectionPanelView
    {
        /// <summary>
        /// 미발견 칸 USS 클래스
        /// </summary>
        private const string UnknownClass = "collection-cell--unknown";

        /// <summary>
        /// 완성 보너스 적용 중 USS 클래스
        /// </summary>
        private const string ActiveBonusClass = "collection-region-bonus--active";

        /// <summary>
        /// 달성한 최대 크기 USS 클래스
        /// </summary>
        private const string ReachedSizeClass = "collection-size--reached";

        /// <summary>
        /// 가치 보너스 값 USS 클래스
        /// </summary>
        private const string BonusValueClass = "collection-value--bonus";

        /// <summary>
        /// 아직 보너스가 없는 값 USS 클래스
        /// </summary>
        private const string PendingValueClass = "collection-value--pending";

        /// <summary>
        /// 희귀도 배지 USS 클래스 (뒤에 희귀도 ID)
        /// </summary>
        private const string RarityClassPrefix = "collection-rarity--";

        /// <summary>
        /// 미발견 물고기 실루엣 색
        /// </summary>
        private static readonly Color SilhouetteColor = new(0f, 0f, 0f, 0.55f);

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private readonly GameContext _context;

        /// <summary>
        /// 전체 발견 수 라벨
        /// </summary>
        private readonly Label _summary;

        /// <summary>
        /// 물고기 스프라이트 카탈로그
        /// </summary>
        private readonly ArtCatalog _art;

        /// <summary>
        /// 물고기 칸 목록
        /// </summary>
        private readonly List<CellView> _cells = new();

        /// <summary>
        /// 지역 제목 목록
        /// </summary>
        private readonly List<RegionView> _regions = new();

        public CollectionPanelView(ScrollView container, GameContext context, ArtCatalog art)
        {
            _context = context;
            _art = art;
            _summary = AddChild(container, new Label(), "collection-summary");
            CreateMilestoneGuide(container);

            foreach (RegionRow region in context.Tables.Regions)
            {
                CreateRegionSection(container, region);
            }
        }

        private void CreateMilestoneGuide(VisualElement parent)
        {
            VisualElement guide = AddChild(parent, new VisualElement(), "collection-guide");

            AddChild(guide, new Label("많이 잡을수록 그 물고기의 가치가 올라간다냥!"), "collection-guide-title");
            VisualElement row = AddChild(guide, new VisualElement(), "collection-guide-row");

            foreach (CollectionMilestoneRow milestone in _context.Tables.CollectionMilestones)
            {
                VisualElement step = AddChild(row, new VisualElement(), "collection-guide-step");

                AddChild(step, new Label($"{milestone.count:N0}마리"), "collection-guide-count");
                AddChild(step, new Label($"+{UiFormat.Effect(milestone.bonusPercent)}%"), "collection-guide-bonus");
            }
        }

        private void CreateRegionSection(ScrollView container, RegionRow region)
        {
            VisualElement header = AddChild(container, new VisualElement(), "collection-region-header");
            Label title = AddChild(header, new Label(), "collection-region-title");
            Label bonus = AddChild(header, new Label(), "collection-region-bonus");
            VisualElement grid = AddChild(container, new VisualElement(), "collection-grid");

            _regions.Add(new RegionView { Region = region, Title = title, Bonus = bonus });
            foreach (FishRow fish in _context.Tables.GetFishInRegion(region.id))
            {
                CreateCell(grid, fish);
            }
        }

        private void CreateCell(VisualElement grid, FishRow fish)
        {
            VisualElement root = AddChild(grid, new VisualElement(), "collection-cell");
            VisualElement portrait = AddChild(root, new VisualElement(), "collection-portrait");
            VisualElement icon = AddChild(portrait, new VisualElement(), "collection-icon");
            VisualElement text = AddChild(root, new VisualElement(), "collection-text");
            Label name = AddChild(text, new Label(), "collection-name");
            List<Label> sizes = CreateSizeLabels(CreateRow(text, "최대 크기"));
            Label count = AddChild(CreateRow(text, "포획 수"), new Label(), "collection-value");
            Label bonus = AddChild(CreateRow(text, "가치"), new Label(), "collection-value");

            CreateRarityBadge(portrait, _context.Tables.GetRarity(fish.rarityId));
            UiSprites.Apply(icon, _art, fish.spriteKey);
            _cells.Add(new CellView
            {
                Fish = fish, Root = root, Icon = icon, Name = name,
                Sizes = sizes, Count = count, Bonus = bonus
            });
        }

        private static void CreateRarityBadge(VisualElement parent, RarityRow rarity)
        {
            Label badge = AddChild(parent, new Label(rarity.name), "collection-rarity");

            badge.AddToClassList(RarityClassPrefix + rarity.id);
        }

        private static VisualElement CreateRow(VisualElement parent, string title)
        {
            VisualElement row = AddChild(parent, new VisualElement(), "collection-row");

            AddChild(row, new Label(title), "collection-row-title");
            return row;
        }

        private List<Label> CreateSizeLabels(VisualElement row)
        {
            List<Label> sizes = new();

            foreach (SizeGradeRow size in _context.Tables.SizeGrades)
            {
                sizes.Add(AddChild(row, new Label(size.name), "collection-size"));
            }

            return sizes;
        }

        private static T AddChild<T>(VisualElement parent, T element, string className) where T : VisualElement
        {
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        public void Refresh()
        {
            CollectionSystem collection = _context.Collection;

            UiText.SetIfChanged(_summary,
                $"발견한 물고기 종류 ( {collection.DiscoveredCount} / {_context.Tables.Fish.Count} )");
            foreach (RegionView region in _regions)
            {
                RefreshRegionTitle(region, collection);
            }

            foreach (CellView cell in _cells)
            {
                RefreshCell(cell, collection);
            }
        }

        private void RefreshRegionTitle(RegionView region, CollectionSystem collection)
        {
            IReadOnlyList<FishRow> fishList = _context.Tables.GetFishInRegion(region.Region.id);
            int found = 0;

            foreach (FishRow fish in fishList)
            {
                if (collection.IsDiscovered(fish.id))
                {
                    found++;
                }
            }

            bool isComplete = collection.IsRegionComplete(region.Region.id);
            string bonus = $"{region.Region.name} 물고기 가치 +{UiFormat.Effect(collection.RegionCompleteBonusPercent)}%";

            region.Bonus.EnableInClassList(ActiveBonusClass, isComplete);
            UiText.SetIfChanged(region.Title, $"{region.Region.name}  ( {found} / {fishList.Count} )");
            UiText.SetIfChanged(region.Bonus,
                isComplete ? $"완성 보너스 적용 중 : {bonus}" : $"{fishList.Count}종 모두 발견하면 {bonus}");
        }

        private void RefreshCell(CellView cell, CollectionSystem collection)
        {
            CollectionEntry entry = collection.GetEntry(cell.Fish.id);
            bool isKnown = entry != null && entry.count > 0;

            cell.Root.EnableInClassList(UnknownClass, !isKnown);
            cell.Icon.style.unityBackgroundImageTintColor = isKnown ? Color.white : SilhouetteColor;
            if (!isKnown)
            {
                UiText.SetIfChanged(cell.Name, "???");
                return;
            }

            UiText.SetIfChanged(cell.Name, cell.Fish.name);
            RefreshSizes(cell.Sizes, entry.maxSizeIndex);
            UiText.SetIfChanged(cell.Count, $"{BigNumberFormatter.Format(entry.count)}마리");
            RefreshBonus(cell.Bonus, collection.GetSpeciesBonusPercent(cell.Fish.id));
        }

        private static void RefreshSizes(List<Label> sizes, int maxSizeIndex)
        {
            for (int i = 0; i < sizes.Count; i++)
            {
                sizes[i].EnableInClassList(ReachedSizeClass, i == maxSizeIndex);
            }
        }

        private void RefreshBonus(Label label, double bonus)
        {
            bool hasBonus = bonus > 0;

            label.EnableInClassList(BonusValueClass, hasBonus);
            label.EnableInClassList(PendingValueClass, !hasBonus);
            UiText.SetIfChanged(label, hasBonus ? $"+{UiFormat.Effect(bonus)}%" : BuildFirstMilestoneText());
        }

        private string BuildFirstMilestoneText()
        {
            IReadOnlyList<CollectionMilestoneRow> milestones = _context.Tables.CollectionMilestones;

            return milestones.Count > 0 ? $"{milestones[0].count:N0}마리부터" : "-";
        }

        private class CellView
        {
            /// <summary>
            /// 물고기 표 행
            /// </summary>
            public FishRow Fish;

            /// <summary>
            /// 칸 요소
            /// </summary>
            public VisualElement Root;

            /// <summary>
            /// 물고기 아이콘
            /// </summary>
            public VisualElement Icon;

            /// <summary>
            /// 이름 라벨
            /// </summary>
            public Label Name;

            /// <summary>
            /// 크기 등급 라벨 목록 (작은 순)
            /// </summary>
            public List<Label> Sizes;

            /// <summary>
            /// 포획 수 라벨
            /// </summary>
            public Label Count;

            /// <summary>
            /// 종별 가치 보너스 라벨
            /// </summary>
            public Label Bonus;
        }

        private class RegionView
        {
            /// <summary>
            /// 지역 표 행
            /// </summary>
            public RegionRow Region;

            /// <summary>
            /// 지역 제목 라벨
            /// </summary>
            public Label Title;

            /// <summary>
            /// 지역 완성 보너스 라벨
            /// </summary>
            public Label Bonus;
        }
    }
}
