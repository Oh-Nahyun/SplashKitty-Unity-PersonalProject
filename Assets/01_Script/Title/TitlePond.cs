using System;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.InGame;
using SplashKitty.OutGame;
using UnityEngine;

namespace SplashKitty.Title
{
    /// <summary>
    /// 타이틀 배경 연못 (인게임 연못, 물고기, 고양이를 그대로 사용. 진행 기록과는 무관)
    /// </summary>
    public class TitlePond : MonoBehaviour
    {
        /// <summary>
        /// 물고기 수를 늘리는 업그레이드 ID
        /// </summary>
        private const string FishCountUpgradeId = "pond_expand";

        /// <summary>
        /// 배경에 더 띄울 물고기 수
        /// </summary>
        private const int ExtraFish = 9;

        /// <summary>
        /// 검은 고양이 크기 배율
        /// </summary>
        private const float MainCatSize = 1.2f;

        /// <summary>
        /// 삼색 고양이 크기 배율
        /// </summary>
        private const float FriendCatSize = .85f;

        /// <summary>
        /// 배경 연못 영역 (배경 그림이 없을 때만 쓰임)
        /// </summary>
        private static readonly PondArea FallbackArea = new(Vector2.zero, new Vector2(7f, 4f));

        /// <summary>
        /// 검은 고양이 위치
        /// </summary>
        private static readonly Vector2 MainCatPosition = new(-.9f, -1.55f);

        /// <summary>
        /// 삼색 고양이 위치
        /// </summary>
        private static readonly Vector2 FriendCatPosition = new(1.9f, -1.05f);

        /// <summary>
        /// 연못 표시
        /// </summary>
        private PondView _pond;

        public Color WaterColor => _pond.WaterColor;

        public void Build(Camera targetCamera, GameTables tables)
        {
            RegionRow region = tables.Regions[0];
            UserData data = UserData.CreateNew(region.id);

            data.upgrades.Add(new UpgradeState { id = FishCountUpgradeId, level = ExtraFish });
            GameContext context = new(tables, data);

            _pond = CreateChild<PondView>("Pond");
            _pond.Initialize(FallbackArea, targetCamera, PondArt.Get("PondWater"));
            _pond.ApplyRegion(region);

            FishSpawner spawner = CreateChild<FishSpawner>("Fish");
            spawner.Initialize(context, new FishRoller(tables, context.Upgrades, Environment.TickCount));
            spawner.SetTint(_pond.Tint);

            ArtCatalog art = Resources.Load<ArtCatalog>(ArtCatalog.ResourcePath);
            Sprite blueRing = art != null ? art.Get(ArtCatalog.Keys.SwimRingBlue) : null;
            MainCatMotion friend = CreateChild<MainCatMotion>("CalicoCat");
            friend.Build(targetCamera, spawner, 1, Color.white, FriendCatSize, tube: blueRing, start: FriendCatPosition);

            MainCatMotion cat = CreateChild<MainCatMotion>("BlackCat");
            cat.Build(targetCamera, spawner, 0, Color.white, MainCatSize, start: MainCatPosition);
            spawner.BindCat(cat);
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            GameObject go = new(childName);

            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
