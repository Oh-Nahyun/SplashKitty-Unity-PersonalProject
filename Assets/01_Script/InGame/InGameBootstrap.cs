using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.Network;
using SplashKitty.OutGame;
using SplashKitty.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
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
        /// 웹의 자동 저장 주기 (초). 탭을 닫을 때는 저장할 기회가 없어 짧게 둠
        /// </summary>
        private const float WebAutosaveInterval = 3f;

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
        private const float HudBottomPixels = 200f;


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
        /// 동기화 알림 표시 시간 (초)
        /// </summary>
        private const float SyncToastDuration = 4f;

        /// <summary>
        /// 타이틀에서 넘어온 플레이 정보
        /// </summary>
        private GameSession _session;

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
        /// 배경 음악
        /// </summary>
        private BgmPlayer _bgm;

        /// <summary>
        /// 메인 고양이
        /// </summary>
        private MainCatMotion _mainCat;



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

        /// <summary>
        /// 물속에서 고개를 들고 나오는 등장 연출
        /// </summary>
        private SurfacingIntro _intro;

        /// <summary>
        /// 메인 고양이 앞발 조작
        /// </summary>
        private MainCatPaw _paw;

        /// <summary>
        /// 피버 타임
        /// </summary>
        private FeverTime _fever;

        /// <summary>
        /// 연못 효과음
        /// </summary>
        private InGameSfx _sfx;

        /// <summary>
        /// 연출을 보여줄 카메라
        /// </summary>
        private Camera _camera;

        private async void Start()
        {
            Camera targetCamera = Camera.main;
            CancellationToken token = destroyCancellationToken;

            if (targetCamera == null)
            {
                Debug.LogError("[InGame] MainCamera 태그가 붙은 카메라가 없음");
                return;
            }

            // 데이터를 읽는 동안에도 빈 화면 대신 물속이 보이도록 먼저 덮음
            _camera = targetCamera;
            _intro = SurfacingIntro.Begin(targetCamera);
            _session = GameSession.Current;
            if (_session == null)
            {
                // 타이틀을 거치지 않고 이 씬을 바로 실행한 경우 게스트로 시작
                _session = await CreateGuestSessionOrNullAsync(token);
                if (_session == null) return;
            }

            _context = new GameContext(_session.Tables, _session.Data);
            float autosaveInterval = (float)_session.Tables.GetConst(GameConstKeys.AutosaveInterval, DefaultAutosaveInterval);

            if (Application.platform == RuntimePlatform.WebGLPlayer) autosaveInterval = Mathf.Min(autosaveInterval, WebAutosaveInterval);
            _saver = new UserDataSaver(_session.Repository, _context.Data, autosaveInterval);

            BuildScene(targetCamera);

            _context.Changed += _saver.MarkDirty;
            _context.Regions.Changed += OnRegionChanged;
            PlayIntro();
            BindSync();
        }

        private async Task<GameSession> CreateGuestSessionOrNullAsync(CancellationToken token)
        {
            _repository = CreateUserDataRepository();
            try
            {
                GameTables tables = await LoadTablesOrNullAsync(token);
                if (tables == null) return null;

                UserData data = await LoadUserDataOrNullAsync(token);

                return new GameSession(tables, data ?? UserData.CreateNew(tables.Regions[0].id), _repository, null);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
        }

        private void BindSync()
        {
            if (_session.Repository is not SyncedUserDataRepository synced) return;

            synced.StateChanged += OnSyncStateChanged;
        }

        private void OnDestroy()
        {
            if (_session?.Repository is SyncedUserDataRepository synced)
            {
                synced.StateChanged -= OnSyncStateChanged;
            }
        }

        private void OnSyncStateChanged(SyncState state)
        {
            SfxPlayer.PlayUi(SfxPlayer.Toast);
            _hud.ShowToast(state switch
            {
                SyncState.Online => "다시 연결됐다냥! 기록을 서버에 올렸다냥.",
                SyncState.Offline => "연결이 끊겼다냥. 기록은 기기에 저장해 뒀다가 올린다냥.",
                SyncState.Conflict => "다른 기기에서 연못이 바뀌었다냥. 타이틀에서 이어 할 기록을 골라달라냥!",
                _ => "로그인이 만료됐다냥. 타이틀에서 다시 로그인해달라냥!",
            }, SyncToastDuration);
        }

        // 풍덩 빠져 화면이 물로 덮인 사이에 씬을 바꾸고, 타이틀 연못에서 물 밖으로 나옴
        private async void ReturnToTitle()
        {
            _saver.SaveIfDirty();
            try
            {
                Color waterColor = _pond.WaterColor;

                TransitionSound.Play(TransitionSound.Enter);
                (_, bool isSkipped) = await DiveAsync();

                _saver.SaveIfDirty();
                SurfacingIntro.CarryToNextScene(waterColor, isSkipped);
                SceneManager.LoadScene(GameSession.TitleScene);
            }
            catch (OperationCanceledException)
            {
            }
        }

        // 물에 잠긴 채 작별 인사를 하고 끔. 연출 중 바뀐 기록은 OnApplicationQuit에서 저장
        private async void QuitGame()
        {
            _saver.SaveIfDirty();
            try
            {
                TransitionSound.Play(TransitionSound.Exit);
                await DiveAsync();
                await CreateChild<FarewellView>("Farewell")
                    .PlayAsync(panelSettings, _skins[SavedSkinIndex()].Happy, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // 물 밖으로 나올 때까지 HUD를 숨기고 앞발 조작을 잠금
        private void PlayIntro()
        {
            if (_intro == null) return;

            SetPlayable(false);
            _intro.Rise(_pond.WaterColor, _hud.SetReveal, () => SetPlayable(true));
        }

        // 조작할 수 없는 동안에는 피버 시간도 멈추고 연못 효과음도 내지 않음
        private void SetPlayable(bool isPlayable)
        {
            _paw.enabled = isPlayable;
            _fever.enabled = isPlayable;
            _sfx.enabled = isPlayable;
        }

        // 조작을 잠그고 HUD와 음악을 지우며 지금 연못에 풍덩 빠짐
        private Task<(WaterLens Lens, bool IsSkipped)> DiveAsync()
        {
            SetPlayable(false);
            _bgm.Stop();
            return DiveTransition.PlayAsync(_camera, _pond.WaterColor, _hud.SetReveal, destroyCancellationToken, canSkip: true);
        }

        // 풍덩 빠져 화면이 물로 덮인 사이에 연못을 바꾸고, 새 연못에서 물 밖으로 나옴
        private async void TravelTo(RegionRow region)
        {
            try
            {
                TransitionSound.Play(TransitionSound.Enter);

                (WaterLens lens, bool isSkipped) = await DiveAsync();

                // 앞선 등장 연출의 물방울이 아직 마르는 중이면 정리
                if (_intro) Destroy(_intro);

                _context.Regions.TrySelect(region);
                _intro = SurfacingIntro.Begin(lens, isSkipped);
                PlayIntro();
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (_intro) return;

            _hud.SetReveal(1f);
            SetPlayable(true);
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

        // 다른 탭이나 창으로 옮겨 간 채로 닫는 경우에 대비
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _saver != null)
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
            BuildFishSpawner();

            _mainCat = CreateChild<MainCatMotion>("MainCatFloat");
            _mainCat.Build(targetCamera, _spawner, SavedSkinIndex(), mainCatColor);
            _spawner.BindCat(_mainCat);
            BuildLensDrops(targetCamera);
            Rect catBounds = ComputeCatBounds(playArea);
            EchoResonance echo = BuildEcho(catchService);

            HelperCats helpers = BuildHelperCats(catchService, area, catBounds);
            BuildHud(targetCamera, catchService);
            BuildFever(catchService);
            BuildMainCatPaw(targetCamera, catchService, echo, _mainCat);
            _sfx = CreateChild<InGameSfx>("Sfx");
            _sfx.Initialize(_context, catchService, _fever, echo, _mainCat, helpers);
            _bgm = CreateChild<BgmPlayer>("Bgm");
            ApplyCurrentRegion();
        }

        // 고양이가 고개를 털면 카메라에도 물방울이 튐
        private void BuildLensDrops(Camera targetCamera)
        {
            LensDrops drops = LensDrops.Attach(targetCamera);
            if (drops == null) return;

            _mainCat.Shaken += drops.Splash;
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
            _pond.Initialize(area, targetCamera, PondArt.Get("PondWater"));
            _pond.ShowSunGlint();
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            GameObject go = new(childName);

            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private void BuildFishSpawner()
        {
            FishRoller roller = new(_context.Tables, _context.Upgrades, Environment.TickCount);

            _spawner = CreateChild<FishSpawner>("Fish");
            _spawner.Initialize(_context, roller);
        }

        private int SavedSkinIndex() => Mathf.Clamp(_context.Data.catSkinIndex, 0, _skins.Length - 1);

        private EchoResonance BuildEcho(CatchService catchService)
        {
            EchoResonance echo = CreateChild<EchoResonance>("Echo");

            echo.Initialize(_context, _spawner, catchService, _mainCat);
            return echo;
        }

        private HelperCats BuildHelperCats(CatchService catchService, PondArea area, Rect catBounds)
        {
            HelperCats helpers = CreateChild<HelperCats>("HelperCats");
            CatSkin[] helperSkins = { _skins[_skins.Length - 1], _skins[0] };

            helpers.Initialize(_context, _spawner, catchService, area, catBounds, helperSkins,
                GetSprite(ArtCatalog.Keys.SwimRingBlue), _mainCat);
            return helpers;
        }

        private void BuildHud(Camera targetCamera, CatchService catchService)
        {
            _hud = CreateChild<InGameHud>("HUD");
            _hud.Initialize(_context, catchService, targetCamera, artCatalog, panelSettings, hudLayout, uiFont);
            _hud.SetSkinIcon(_skins[SavedSkinIndex()].Idle);
            _hud.SkinButtonClicked += CycleSkin;
            _hud.SetAccount(_session.AccountName, ServerServices.GetOrNull() != null);
            _hud.RegionRequested += TravelTo;
            _hud.TitleRequested += ReturnToTitle;
            _hud.QuitRequested += QuitGame;
        }

        private void CycleSkin()
        {
            if (_skins.Length <= 1)
            {
                SfxPlayer.PlayUi(SfxPlayer.Denied);
                _hud.ShowToast("다른 고양이는 아직 준비 중이다냥!");
                return;
            }

            int index = (_context.Data.catSkinIndex + 1) % _skins.Length;

            _context.Data.catSkinIndex = index;
            _mainCat.SetSkin(index);
            SfxPlayer.PlayUi(SfxPlayer.Meow);
            _hud.SetSkinIcon(_skins[index].Idle);
            _saver.MarkDirty();
        }

        private void BuildFever(CatchService catchService)
        {
            _fever = CreateChild<FeverTime>("Fever");
            _fever.Initialize(_context.Tables);
            catchService.BindFever(_fever);
            _fever.Started += () => _mainCat.BeginFever(_fever.StrikeTimeScale, _fever.StrikeCooldown);
            _fever.Ended += _mainCat.EndFever;
            _fever.Ended += () => catchService.HoldCombo(MainCatMotion.PlungeDuration);
            _hud.BindFever(_fever);
        }

        private void BuildMainCatPaw(Camera targetCamera, CatchService catchService,
            EchoResonance echo, MainCatMotion mainRider)
        {
            _paw = CreateChild<MainCatPaw>("MainCatPaw");
            _paw.Initialize(targetCamera, _context, _spawner, catchService, echo, mainRider, _hud.IsPointerOverUi);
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
            RegionRow region = _context.Regions.Current;

            _currentRegionId = region.id;
            _pond.ApplyRegion(region);
            _spawner.SetTint(_pond.Tint);
            _fever.SetRegion(region);
            _bgm.Play(region.bgm);
        }

        private void OnRegionChanged()
        {
            RegionRow region = _context.Regions.Current;

            if (region.id != _currentRegionId)
            {
                ApplyCurrentRegion();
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
