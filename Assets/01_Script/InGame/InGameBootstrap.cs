using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.OutGame;
using SplashKitty.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.InGame
{
    public class InGameBootstrap : MonoBehaviour
    {
        [Header("아트 카탈로그")]
        [SerializeField] private ArtCatalog artCatalog;

        [Header("UI 패널 설정")]
        [SerializeField] private PanelSettings panelSettings;

        [Header("HUD 레이아웃")]
        [SerializeField] private VisualTreeAsset hudLayout;

        [Header("UI 폰트")]
        [SerializeField] private Font uiFont;

        [Header("메인 고양이 스프라이트 틴트")]
        [SerializeField] private Color mainCatColor = Color.white;

        /// <summary>
        /// 기획 데이터에 값이 없을 때 쓰는 자동 저장 주기 (초)
        /// </summary>
        private const double DefaultAutosaveInterval = 30;

        /// <summary>
        /// HUD 기준 화면 높이 (px)
        /// </summary>
        private const float HudReferenceHeight = 1080f;

        /// <summary>
        /// HUD 상단 바 높이 (px)
        /// </summary>
        private const float HudTopPixels = 110f;

        /// <summary>
        /// HUD 하단 카드 줄 높이 (px)
        /// </summary>
        private const float HudBottomPixels = 170f;

        /// <summary>
        /// 메인 고양이 크기 (유닛)
        /// </summary>
        private const float MainCatSize = 2.1f;

        /// <summary>
        /// 메인 고양이 정렬 순서
        /// </summary>
        private const int MainCatSortingOrder = 6;

        /// <summary>
        /// 메인 고양이 대시 속도 (유닛/초)
        /// </summary>
        private const float MainCatDashSpeed = 16f;

        /// <summary>
        /// 튜브 폭 (유닛)
        /// </summary>
        private const float SwimRingWidth = 3.8f;

        /// <summary>
        /// 고양이 기준 튜브 높이 (유닛)
        /// </summary>
        private const float SwimRingOffsetY = -0.6f;

        /// <summary>
        /// 튜브 정렬 순서
        /// </summary>
        private const int SwimRingSortingOrder = 5;

        /// <summary>
        /// 연못 중심에서 메인 고양이까지 왼쪽, 위쪽 거리의 반지름 비율
        /// </summary>
        private static readonly Vector2 MainCatOffset = new(0.12f, 0.3f);

        /// <summary>
        /// 고양이 이동 범위의 플레이 영역 대비 왼쪽, 오른쪽 여백 (유닛)
        /// </summary>
        private static readonly Vector2 CatBoundsInsetX = new(1.9f, 1.9f);

        /// <summary>
        /// 고양이 이동 범위의 플레이 영역 대비 아래, 위 여백 (유닛)
        /// </summary>
        private static readonly Vector2 CatBoundsInsetY = new(1.4f, 1.2f);

        /// <summary>
        /// 플레이 영역 폭, 높이 대비 연못 반지름 비율
        /// </summary>
        private static readonly Vector2 PondFillRatio = new(0.45f, 0.46f);

        /// <summary>
        /// 검은 고양이 앞발 털 색
        /// </summary>
        private static readonly Color BlackPawColor = new(0.2f, 0.175f, 0.175f);

        /// <summary>
        /// 삼색 고양이 앞발 털 색
        /// </summary>
        private static readonly Color CalicoPawColor = new(1f, 0.96f, 0.9f);

        /// <summary>
        /// 게임 시스템 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 유저 데이터 저장소
        /// </summary>
        private IUserDataRepository _repository;

        /// <summary>
        /// 연못 표시
        /// </summary>
        private PondView _pond;

        /// <summary>
        /// 물고기 생성기
        /// </summary>
        private FishSpawner _spawner;

        /// <summary>
        /// 메인 고양이
        /// </summary>
        private CatView _mainCat;

        /// <summary>
        /// 메인 고양이 앞발
        /// </summary>
        private PawStrikeView _mainPaw;

        /// <summary>
        /// 인게임 HUD
        /// </summary>
        private InGameHud _hud;

        /// <summary>
        /// 고를 수 있는 고양이 외형 목록
        /// </summary>
        private CatSkin[] _skins;

        /// <summary>
        /// 연못에 적용한 지역 ID
        /// </summary>
        private string _currentRegionId;

        /// <summary>
        /// 유저 데이터 자동 저장
        /// </summary>
        private UserDataSaver _saver;

        private async void Start()
        {
            Camera targetCamera = Camera.main;
            CancellationToken token = destroyCancellationToken;
            GameTables tables;
            UserData data;

            if (targetCamera == null)
            {
                Debug.LogError("[InGame] MainCamera 태그가 붙은 카메라가 없음");
                return;
            }

            _repository = CreateUserDataRepository();
            try
            {
                tables = await LoadTablesOrNullAsync(token);
                if (tables == null) return;

                data = await LoadUserDataOrNullAsync(token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            _context = new GameContext(tables, data ?? UserData.CreateNew(tables.Regions[0].id));
            float autosaveInterval = (float)tables.GetConst(GameConstKeys.AutosaveInterval, DefaultAutosaveInterval);

            _saver = new UserDataSaver(_repository, _context.Data, autosaveInterval);

            BuildScene(targetCamera);

            _context.Changed += _saver.MarkDirty;
            _context.Regions.Changed += OnRegionChanged;
        }

        private void Update()
        {
            if (_saver == null) return;

            _saver.TickAutosave(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _saver != null)
            {
                _saver.SaveIfDirty();
            }
        }

        private void OnApplicationQuit()
        {
            if (_saver == null) return;

            _saver.SaveIfDirty();
        }

        private static IUserDataRepository CreateUserDataRepository() => new LocalUserDataRepository();

        private static async Task<GameTables> LoadTablesOrNullAsync(CancellationToken token)
        {
            try
            {
                return await CreateTableProvider().LoadAsync(token);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Debug.LogError($"[InGame] 기획 데이터 로드 실패\n{e}");
                return null;
            }
        }

        private static ITableProvider CreateTableProvider() => new LocalTableProvider();

        private async Task<UserData> LoadUserDataOrNullAsync(CancellationToken token)
        {
            try
            {
                return await _repository.LoadAsync(token);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Debug.LogWarning($"[InGame] 유저 데이터 로드 실패 → 새 데이터로 시작\n{e.Message}");
                return null;
            }
        }

        private void BuildScene(Camera targetCamera)
        {
            Rect playArea = ComputePlayArea(targetCamera);
            PondArea area = ComputePondArea(playArea);
            CatchService catchService = new(_context);

            LoadArtCatalogIfMissing();
            LoadSkins();
            BuildPond(area, targetCamera);
            BuildFishSpawner(area);

            FloatBobbing mainCatFloat = BuildMainCat(area);
            SplashEffects splashes = BuildSplashes(playArea);
            Rect catBounds = ComputeCatBounds(playArea);
            CatRider mainRider = BuildMainRider(mainCatFloat, splashes, catBounds);
            EchoResonance echo = BuildEcho(catchService, splashes);

            BuildHelperCats(catchService, splashes, area, catBounds);
            BuildHud(targetCamera, catchService, echo);
            BuildMainCatPaw(targetCamera, catchService, splashes, echo, mainRider);
            ApplyCurrentRegion();
        }

        private static Rect ComputePlayArea(Camera targetCamera)
        {
            float worldHeight = targetCamera.orthographicSize * 2f;
            float worldWidth = worldHeight * targetCamera.aspect;
            float unitsPerPixel = worldHeight / HudReferenceHeight;
            Vector2 center = targetCamera.transform.position;
            float bottom = center.y - worldHeight * 0.5f + HudBottomPixels * unitsPerPixel;
            float top = center.y + worldHeight * 0.5f - HudTopPixels * unitsPerPixel;

            return Rect.MinMaxRect(center.x - worldWidth * 0.5f, bottom, center.x + worldWidth * 0.5f, top);
        }

        private static PondArea ComputePondArea(Rect playArea)
        {
            Vector2 radii = new(playArea.width * PondFillRatio.x, playArea.height * PondFillRatio.y);

            return new PondArea(playArea.center, radii);
        }

        private void LoadArtCatalogIfMissing()
        {
            if (artCatalog == null)
            {
                artCatalog = Resources.Load<ArtCatalog>(ArtCatalog.ResourcePath);
            }

            if (artCatalog == null)
            {
                Debug.LogWarning("[InGame] ArtCatalog 없음 → 임시 도형으로 표시");
            }
        }

        private void LoadSkins()
        {
            CatSkin blackCat = new(GetSprite(ArtCatalog.Keys.CatBlack), GetSprite(ArtCatalog.Keys.CatBlackHappy),
                BlackPawColor);
            CatSkin calicoCat = new(GetSprite(ArtCatalog.Keys.CatCalico), GetSprite(ArtCatalog.Keys.CatCalicoHappy),
                CalicoPawColor);

            _skins = calicoCat.Idle != null ? new[] { blackCat, calicoCat } : new[] { blackCat };
        }

        private Sprite GetSprite(string key) => artCatalog != null ? artCatalog.Get(key) : null;

        private void BuildPond(PondArea area, Camera targetCamera)
        {
            _pond = CreateChild<PondView>("Pond");
            _pond.Initialize(area, targetCamera, GetSprite(ArtCatalog.Keys.PondBackground));
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            GameObject go = new(childName);

            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private void BuildFishSpawner(PondArea area)
        {
            FishRoller roller = new(_context.Tables, _context.Upgrades, Environment.TickCount);

            _spawner = CreateChild<FishSpawner>("Fish");
            _spawner.Initialize(_context, roller, area, artCatalog);
        }

        private FloatBobbing BuildMainCat(PondArea area)
        {
            FloatBobbing floatRoot = CreateChild<FloatBobbing>("MainCatFloat");
            Vector2 offset = new(-area.Radii.x * MainCatOffset.x, area.Radii.y * MainCatOffset.y);
            CatSkin skin = _skins[SavedSkinIndex()];

            floatRoot.SetOrigin(area.Center + offset);
            CreateSwimRing(floatRoot.transform);

            _mainCat = new GameObject("Cat").AddComponent<CatView>();
            _mainCat.transform.SetParent(floatRoot.transform, false);
            _mainCat.Build(skin.Idle, skin.Happy, mainCatColor, MainCatSize, MainCatSortingOrder);
            return floatRoot;
        }

        private int SavedSkinIndex() => Mathf.Clamp(_context.Data.catSkinIndex, 0, _skins.Length - 1);

        private void CreateSwimRing(Transform floatRoot)
        {
            Sprite ringSprite = GetSprite(ArtCatalog.Keys.SwimRing);

            if (ringSprite == null) return;

            SpriteRenderer ring = new GameObject("SwimRing").AddComponent<SpriteRenderer>();
            Transform ringTransform = ring.transform;

            ringTransform.SetParent(floatRoot, false);
            ringTransform.localPosition = new Vector3(0f, SwimRingOffsetY, 0f);
            ringTransform.localScale = Vector3.one * (SwimRingWidth / ringSprite.bounds.size.x);
            ring.sprite = ringSprite;
            ring.sortingOrder = SwimRingSortingOrder;
        }

        private SplashEffects BuildSplashes(Rect playArea)
        {
            SplashEffects splashes = CreateChild<SplashEffects>("Effects");

            splashes.Initialize(_mainCat.transform, playArea);
            return splashes;
        }

        private CatRider BuildMainRider(FloatBobbing mainCatFloat, SplashEffects splashes, Rect catBounds)
        {
            CatRider rider = mainCatFloat.gameObject.AddComponent<CatRider>();
            Sprite handSprite = GetSprite(ArtCatalog.Keys.Paw);
            Sprite armSprite = GetSprite(ArtCatalog.Keys.PawArm);

            _mainPaw = CreateChild<PawStrikeView>("PawStrike");
            _mainPaw.Initialize(mainCatFloat.transform, handSprite, armSprite, 1f, MainCatSortingOrder);
            _mainPaw.SetFurColor(_skins[SavedSkinIndex()].Paw);
            rider.Initialize(mainCatFloat, _mainCat, _mainPaw, splashes, catBounds, MainCatDashSpeed);
            return rider;
        }

        private EchoResonance BuildEcho(CatchService catchService, SplashEffects splashes)
        {
            EchoResonance echo = CreateChild<EchoResonance>("Echo");

            echo.Initialize(_context, _spawner, catchService, splashes, _mainCat);
            return echo;
        }

        private void BuildHelperCats(CatchService catchService, SplashEffects splashes, PondArea area, Rect catBounds)
        {
            HelperCats helpers = CreateChild<HelperCats>("HelperCats");
            CatSkin[] helperSkins = { _skins[_skins.Length - 1], _skins[0] };

            helpers.Initialize(_context, _spawner, catchService, splashes, area, catBounds, helperSkins,
                GetSprite(ArtCatalog.Keys.SwimRingBlue));
        }

        private void BuildHud(Camera targetCamera, CatchService catchService, EchoResonance echo)
        {
            _hud = CreateChild<InGameHud>("HUD");
            _hud.Initialize(_context, catchService, targetCamera, artCatalog, panelSettings, hudLayout, uiFont,
                effectType => effectType == UpgradeEffectType.EchoRadius ? echo.Charge01 : -1f);
            _hud.SetSkinIcon(_skins[SavedSkinIndex()].Idle);
            _hud.SkinButtonClicked += CycleSkin;
        }

        private void CycleSkin()
        {
            if (_skins.Length <= 1)
            {
                _hud.ShowToast("다른 고양이는 아직 준비 중이다냥!");
                return;
            }

            int index = (_context.Data.catSkinIndex + 1) % _skins.Length;

            _context.Data.catSkinIndex = index;
            _mainCat.SetSkin(_skins[index].Idle, _skins[index].Happy);
            _mainPaw.SetFurColor(_skins[index].Paw);
            _hud.SetSkinIcon(_skins[index].Idle);
            _saver.MarkDirty();
        }

        private void BuildMainCatPaw(Camera targetCamera, CatchService catchService, SplashEffects splashes,
            EchoResonance echo, CatRider mainRider)
        {
            MainCatPaw paw = CreateChild<MainCatPaw>("MainCatPaw");

            paw.Initialize(targetCamera, _context, _spawner, catchService, splashes, echo, mainRider, _hud.IsPointerOverUi);
        }

        private static Rect ComputeCatBounds(Rect playArea)
        {
            Rect bounds = Rect.MinMaxRect(playArea.xMin + CatBoundsInsetX.x, playArea.yMin + CatBoundsInsetY.x,
                playArea.xMax - CatBoundsInsetX.y, playArea.yMax - CatBoundsInsetY.y);

            if (bounds.width < 0f)
            {
                bounds.xMin = bounds.xMax = playArea.center.x;
            }

            if (bounds.height < 0f)
            {
                bounds.yMin = bounds.yMax = playArea.center.y;
            }

            return bounds;
        }

        private void ApplyCurrentRegion()
        {
            _currentRegionId = _context.Regions.Current.id;
            _pond.ApplyRegion(_context.Regions.Current);
        }

        private void OnRegionChanged()
        {
            RegionRow region = _context.Regions.Current;

            if (region.id != _currentRegionId)
            {
                _currentRegionId = region.id;
                _pond.ApplyRegion(region);
                _spawner.DismissAll();
            }

            _saver.SaveNow();
        }

        [ContextMenu("로컬 유저 데이터 삭제")]
        private void DeleteLocalUserData()
        {
            LocalUserDataRepository.DeleteSaveFile();
            Debug.Log("[InGame] 로컬 유저 데이터 삭제 완료 (다음 실행부터 새 데이터)");
        }
    }
}
