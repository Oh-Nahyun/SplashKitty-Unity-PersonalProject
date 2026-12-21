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
        /// 발견한 물고기 아이콘에 입히는 종 색 비율
        /// </summary>
        private const float SpeciesTintAmount = 0.35f;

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

            foreach (RegionRow region in context.Tables.Regions)
            {
                CreateRegionSection(container, region);
            }
        }

        private void CreateRegionSection(ScrollView container, RegionRow region)
        {
            Label title = AddChild(container, new Label(), "collection-region-title");
            VisualElement grid = AddChild(container, new VisualElement(), "collection-grid");

            _regions.Add(new RegionView { Region = region, Title = title });
            foreach (FishRow fish in _context.Tables.GetFishInRegion(region.id))
            {
                CreateCell(grid, fish);
            }
        }

        private void CreateCell(VisualElement grid, FishRow fish)
        {
            VisualElement root = AddChild(grid, new VisualElement(), "collection-cell");
            VisualElement icon = AddChild(root, new VisualElement(), "collection-icon");
            VisualElement text = AddChild(root, new VisualElement(), "collection-text");
            Label name = AddChild(text, new Label(), "collection-name");
            Label detail = AddChild(text, new Label(), "collection-detail");
            Color tint = Color.Lerp(Color.white, ColorUtil.Parse(fish.color), SpeciesTintAmount);

            root.style.borderLeftColor = ColorUtil.Parse(_context.Tables.GetRarity(fish.rarityId).color);
            UiSprites.Apply(icon, _art, fish.spriteKey);
            _cells.Add(new CellView { Fish = fish, Root = root, Icon = icon, Tint = tint, Name = name, Detail = detail });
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

            UiText.SetIfChanged(_summary, $"발견한 물고기 {collection.DiscoveredCount} / {_context.Tables.Fish.Count}");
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

            bool isComplete = found == fishList.Count && found > 0;
            string completeText = isComplete ? "  ·  완성 보너스 적용" : string.Empty;

            UiText.SetIfChanged(region.Title, $"{region.Region.name}  ({found}/{fishList.Count}){completeText}");
        }

        private void RefreshCell(CellView cell, CollectionSystem collection)
        {
            CollectionEntry entry = collection.GetEntry(cell.Fish.id);
            bool isKnown = entry != null && entry.count > 0;

            cell.Root.EnableInClassList(UnknownClass, !isKnown);
            cell.Icon.style.unityBackgroundImageTintColor = isKnown ? cell.Tint : SilhouetteColor;
            if (!isKnown)
            {
                UiText.SetIfChanged(cell.Name, "???");
                UiText.SetIfChanged(cell.Detail, string.Empty);
                return;
            }

            UiText.SetIfChanged(cell.Name, cell.Fish.name);
            UiText.SetIfChanged(cell.Detail, BuildDetailText(cell, entry, collection));
        }

        private string BuildDetailText(CellView cell, CollectionEntry entry, CollectionSystem collection)
        {
            IReadOnlyList<SizeGradeRow> sizes = _context.Tables.SizeGrades;
            double bonus = collection.GetSpeciesBonusPercent(cell.Fish.id);
            bool hasMaxSize = entry.maxSizeIndex >= 0 && entry.maxSizeIndex < sizes.Count;
            string maxSize = hasMaxSize ? sizes[entry.maxSizeIndex].name : "-";
            string bonusText = bonus > 0 ? $"\n가치 +{UiFormat.Effect(bonus)}%" : string.Empty;

            return $"{BigNumberFormatter.Format(entry.count)}마리 · 최대 {maxSize}" + bonusText;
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
            /// 발견했을 때 아이콘 색
            /// </summary>
            public Color Tint;

            /// <summary>
            /// 이름 라벨
            /// </summary>
            public Label Name;

            /// <summary>
            /// 포획 수와 보너스 라벨
            /// </summary>
            public Label Detail;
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
        }
    }
}
