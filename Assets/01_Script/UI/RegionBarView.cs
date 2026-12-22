using System;
using System.Collections.Generic;
using SplashKitty.Data;
using SplashKitty.OutGame;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public class RegionBarView
    {
        /// <summary>
        /// 지역 버튼 USS 클래스
        /// </summary>
        private const string ButtonClass = "region-button";

        /// <summary>
        /// 현재 지역 버튼 USS 클래스
        /// </summary>
        private const string CurrentClass = "region-button--current";

        /// <summary>
        /// 잠긴 지역 버튼 USS 클래스
        /// </summary>
        private const string LockedClass = "region-button--locked";

        /// <summary>
        /// 바로 해금 가능한 지역 버튼 USS 클래스
        /// </summary>
        private const string AffordableClass = "region-button--affordable";

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private readonly GameContext _context;

        /// <summary>
        /// 지역을 고른 뒤 부를 함수
        /// </summary>
        private readonly Action _onSelected;

        /// <summary>
        /// 지역 표 행과 버튼 목록
        /// </summary>
        private readonly List<(RegionRow row, Button button)> _buttons = new();

        public RegionBarView(VisualElement container, GameContext context, Action onSelected)
        {
            _context = context;
            _onSelected = onSelected;

            foreach (RegionRow region in context.Tables.Regions)
            {
                Button button = new(() => OnClick(region));

                button.AddToClassList(ButtonClass);
                container.Add(button);
                _buttons.Add((region, button));
            }
        }

        private void OnClick(RegionRow row)
        {
            RegionSystem regions = _context.Regions;

            if (!regions.IsUnlocked(row.id) && !regions.TryUnlock(row)) return;

            if (regions.TrySelect(row))
            {
                _onSelected?.Invoke();
            }
        }

        public void Refresh()
        {
            RegionSystem regions = _context.Regions;
            string currentId = regions.Current.id;

            foreach ((RegionRow row, Button button) in _buttons)
            {
                bool isUnlocked = regions.IsUnlocked(row.id);
                bool isCurrent = row.id == currentId;
                RegionLockReason blocker = isUnlocked ? RegionLockReason.None : regions.GetUnlockBlocker(row);

                button.EnableInClassList(CurrentClass, isCurrent);
                button.EnableInClassList(LockedClass, !isUnlocked);
                button.EnableInClassList(AffordableClass, !isUnlocked && blocker == RegionLockReason.None);
                UiText.SetIfChanged(button, $"{row.name}\n{BuildStatusText(row, isCurrent, isUnlocked, blocker)}");
            }
        }

        private static string BuildStatusText(RegionRow row, bool isCurrent, bool isUnlocked, RegionLockReason blocker)
        {
            if (isCurrent) return "현재 위치";
            if (isUnlocked) return "이동";
            if (blocker == RegionLockReason.ComingSoon) return "준비 중";
            if (blocker == RegionLockReason.NeedPrestige) return $"환생 {row.requiredPrestige}회 필요";
            if (blocker == RegionLockReason.NeedPreviousRegion) return "이전 지역 필요";

            return $"해금 {UiFormat.Coins(row.unlockCost)}";
        }
    }
}
