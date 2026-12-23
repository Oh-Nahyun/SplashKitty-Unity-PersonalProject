using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.Core
{
    [CreateAssetMenu(fileName = "ArtCatalog", menuName = "SplashKitty/Art Catalog")]
    public class ArtCatalog : ScriptableObject
    {
        public static class Keys
        {
            /// <summary>
            /// 게임 로고 스프라이트 키
            /// </summary>
            public const string Logo = "logo";

            /// <summary>
            /// 연못 배경 스프라이트 키
            /// </summary>
            public const string PondBackground = "pond_background";

            /// <summary>
            /// 고양이가 탄 튜브 스프라이트 키
            /// </summary>
            public const string SwimRing = "swim_ring";

            /// <summary>
            /// 동료 고양이가 탄 파란 튜브 스프라이트 키
            /// </summary>
            public const string SwimRingBlue = "swim_ring_blue";

            /// <summary>
            /// 검은 고양이 기본 스프라이트 키
            /// </summary>
            public const string CatBlack = "cat_black";

            /// <summary>
            /// 검은 고양이 기쁨 스프라이트 키
            /// </summary>
            public const string CatBlackHappy = "cat_black_happy";

            /// <summary>
            /// 삼색 고양이 기본 스프라이트 키
            /// </summary>
            public const string CatCalico = "cat_calico";

            /// <summary>
            /// 삼색 고양이 기쁨 스프라이트 키
            /// </summary>
            public const string CatCalicoHappy = "cat_calico_happy";

            /// <summary>
            /// 코인 아이콘 스프라이트 키
            /// </summary>
            public const string CoinIcon = "icon_coin";

            /// <summary>
            /// 물고기 아이콘 스프라이트 키
            /// </summary>
            public const string FishIcon = "icon_fish";

            /// <summary>
            /// 도감 아이콘 스프라이트 키
            /// </summary>
            public const string BookIcon = "icon_book";

            /// <summary>
            /// 소리 아이콘 스프라이트 키
            /// </summary>
            public const string SoundIcon = "icon_sound";

            /// <summary>
            /// 소리 꺼짐 아이콘 스프라이트 키
            /// </summary>
            public const string SoundOffIcon = "icon_sound_off";

            /// <summary>
            /// 일시정지 아이콘 스프라이트 키
            /// </summary>
            public const string PauseIcon = "icon_pause";

            /// <summary>
            /// 재생(계속하기) 아이콘 스프라이트 키
            /// </summary>
            public const string PlayIcon = "icon_play";

            /// <summary>
            /// 앞발 발끝 스프라이트 키
            /// </summary>
            public const string Paw = "paw";

            /// <summary>
            /// 앞발 팔 스프라이트 키
            /// </summary>
            public const string PawArm = "paw_arm";
        }

        [Serializable]
        public class Entry
        {
            /// <summary>
            /// 스프라이트 키
            /// </summary>
            public string key;

            /// <summary>
            /// 키에 대응하는 스프라이트
            /// </summary>
            public Sprite sprite;
        }

        [Header("키와 스프라이트 목록")]
        [SerializeField] private List<Entry> entries = new();

        /// <summary>
        /// Resources 폴더 안 에셋 경로
        /// </summary>
        public const string ResourcePath = "ArtCatalog";

        /// <summary>
        /// 키로 찾는 스프라이트 사전
        /// </summary>
        private Dictionary<string, Sprite> _lookup;

        private void OnValidate() => _lookup = null;

        public Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_lookup == null)
            {
                _lookup = BuildLookup();
            }

            return _lookup.TryGetValue(key, out Sprite sprite) ? sprite : null;
        }

        private Dictionary<string, Sprite> BuildLookup()
        {
            Dictionary<string, Sprite> lookup = new();

            foreach (Entry entry in entries)
            {
                if (string.IsNullOrEmpty(entry.key) || entry.sprite == null) continue;

                lookup[entry.key] = entry.sprite;
            }

            return lookup;
        }
    }
}
