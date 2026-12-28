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
        /// 검은 고양이 크기 배율 (인게임과 같은 크기. 물고기 크기도 이 배율을 따름)
        /// </summary>
        private const float MainCatSize = 1f;

        /// <summary>
        /// 삼색 고양이 크기 배율 (인게임 동료 고양이와 같은 크기)
        /// </summary>
        private const float FriendCatSize = HelperCats.HelperScale;

        /// <summary>
        /// 배경 연못 영역 (배경 그림이 없을 때만 쓰임)
        /// </summary>
        private static readonly PondArea FallbackArea = new(Vector2.zero, new Vector2(7f, 4f));

        /// <summary>
        /// 검은 고양이와 삼색 고양이의 높이 (월드 좌표). 가로 위치는 튜브 크기에 맞춰 정함
        /// </summary>
        private const float MainCatHeight = -1.55f, FriendCatHeight = -1.05f;

        /// <summary>
        /// 두 튜브 사이에 띄우는 간격 (월드 좌표)
        /// </summary>
        private const float TubeGap = .15f;

        /// <summary>
        /// 연못 표시
        /// </summary>
        private PondView _pond;

        /// <summary>
        /// 검은 고양이와 삼색 고양이
        /// </summary>
        private MainCatMotion _cat, _friend;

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
            _friend = CreateChild<MainCatMotion>("CalicoCat");
            _friend.Build(targetCamera, spawner, 1, Color.white, FriendCatSize, tube: blueRing);

            _cat = CreateChild<MainCatMotion>("BlackCat");
            _cat.Build(targetCamera, spawner, 0, Color.white, MainCatSize);
            _cat.IsBackdrop = true;
            PlaceCats();
            spawner.BindCat(_cat);
        }

        // 화면 비율이 바뀌면 튜브 크기도 달라질 수 있어 계속 맞춤
        private void Update()
        {
            if (_cat != null) PlaceCats();
        }

        /// <summary>
        /// 두 튜브가 겹치지 않게 나란히 놓고, 한 쌍을 화면 가운데에 맞춤
        /// </summary>
        private void PlaceCats()
        {
            float cat = _cat.TubeRadii.x, friend = _friend.TubeRadii.x;
            float half = cat + friend + TubeGap * .5f;

            _cat.Place(new Vector2(cat - half, MainCatHeight));
            _friend.Place(new Vector2(half - friend, FriendCatHeight));
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            GameObject go = new(childName);

            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
