using System;
using SplashKitty.Core;
using SplashKitty.InGame;
using SplashKitty.OutGame;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public class InGameHud : MonoBehaviour
    {
        /// <summary>
        /// 화면 갱신 주기 (초)
        /// </summary>
        private const float RefreshInterval = 0.1f;

        /// <summary>
        /// 알림 기본 표시 시간 (초)
        /// </summary>
        private const float ToastDuration = 2.4f;

        /// <summary>
        /// 알림이 사라지는 시간 (초)
        /// </summary>
        private const float ToastFadeTime = 0.4f;

        /// <summary>
        /// 포획 알림을 띄우는 최소 희귀도 등급
        /// </summary>
        private const int ToastMinRank = 5;

        /// <summary>
        /// 코인 칸이 튀는 시간 (초)
        /// </summary>
        private const float CoinPulseTime = 0.15f;

        /// <summary>
        /// 코인 칸이 튈 때 커지는 비율
        /// </summary>
        private const float CoinPulseScale = 0.08f;

        /// <summary>
        /// 기본 HUD 레이아웃 Resources 경로
        /// </summary>
        private const string DefaultLayoutPath = "UI/InGameHud";

        /// <summary>
        /// 런타임 테마 Resources 경로
        /// </summary>
        private const string RuntimeThemePath = "UI/UnityDefaultRuntimeTheme";

        /// <summary>
        /// 패널 가로 세로 맞춤 비율
        /// </summary>
        private const float PanelMatch = 0.5f;

        /// <summary>
        /// 꺼진 소리 버튼 USS 클래스
        /// </summary>
        private const string ToolButtonOffClass = "tool-button--off";

        /// <summary>
        /// 피버 타임 중 게이지 USS 클래스
        /// </summary>
        private const string FeverActiveClass = "fever-gauge--active";

        /// <summary>
        /// 충전 중 피버 게이지 문구
        /// </summary>
        private const string FeverChargingText = "피버";

        /// <summary>
        /// 피버 게이지가 다시 그려지는 최소 변화량
        /// </summary>
        private const float FeverRedrawEpsilon = 0.002f;

        /// <summary>
        /// 피버 중 게이지가 두근거리는 속도
        /// </summary>
        private const float FeverPulseSpeed = 9f;

        /// <summary>
        /// 피버 중 게이지가 두근거릴 때 커지는 비율
        /// </summary>
        private const float FeverPulseScale = 0.05f;

        /// <summary>
        /// 등장할 때 상단 바와 카드 줄이 화면 밖에서 미끄러져 들어오는 거리 (px)
        /// </summary>
        private const float RevealSlide = 70f;

        /// <summary>
        /// 켜진 일시정지 버튼 USS 클래스
        /// </summary>
        private const string ToolButtonOnClass = "tool-button--on";

        /// <summary>
        /// 패널 기준 해상도
        /// </summary>
        private static readonly Vector2Int PanelReferenceResolution = new(1920, 1080);

        /// <summary>
        /// 게임 상태 묶음
        /// </summary>
        private GameContext _context;

        /// <summary>
        /// 월드 좌표를 패널 좌표로 바꿀 카메라
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// HUD 최상위 요소
        /// </summary>
        private VisualElement _root;

        /// <summary>
        /// 코인 수 라벨
        /// </summary>
        private Label _coinLabel;

        /// <summary>
        /// 잡은 물고기 수 라벨
        /// </summary>
        private Label _fishCountLabel;

        /// <summary>
        /// 연못 이동 창 버튼
        /// </summary>
        private Button _regionButton;

        /// <summary>
        /// 소리 켜기/끄기 버튼
        /// </summary>
        private Button _soundButton;

        /// <summary>
        /// 일시정지 버튼
        /// </summary>
        private Button _pauseButton;

        /// <summary>
        /// 고양이 선택 버튼 아이콘
        /// </summary>
        private VisualElement _skinIcon;

        /// <summary>
        /// 코인 칸
        /// </summary>
        private VisualElement _coinPill;

        /// <summary>
        /// 알림 라벨
        /// </summary>
        private Label _toast;

        /// <summary>
        /// 창 뒤 어두운 배경
        /// </summary>
        private VisualElement _modalLayer;

        /// <summary>
        /// 연못 이동 창
        /// </summary>
        private VisualElement _regionModal;

        /// <summary>
        /// 도감 창
        /// </summary>
        private VisualElement _collectionModal;

        /// <summary>
        /// 연못 이동 버튼 목록
        /// </summary>
        private RegionBarView _regionList;

        /// <summary>
        /// 업그레이드 카드 줄
        /// </summary>
        private UpgradeCardBarView _upgradeBar;

        /// <summary>
        /// 도감 목록
        /// </summary>
        private CollectionPanelView _collectionPanel;

        /// <summary>
        /// 포획 문구와 날아가는 동전 층
        /// </summary>
        private CatchPopupLayer _popups;

        /// <summary>
        /// 화면 갱신 필요 여부
        /// </summary>
        private bool _isDirty = true;

        /// <summary>
        /// 도감 갱신 필요 여부
        /// </summary>
        private bool _isCollectionDirty = true;

        /// <summary>
        /// 마지막 갱신 뒤 지난 시간 (초)
        /// </summary>
        private float _refreshTimer;

        /// <summary>
        /// 알림 남은 시간 (초)
        /// </summary>
        private float _toastTimer;

        /// <summary>
        /// 코인 칸 튀기 남은 시간 (초)
        /// </summary>
        private float _coinPulse;

        /// <summary>
        /// 화면에 표시 중인 코인 수
        /// </summary>
        private double _shownCoins = double.NaN;

        /// <summary>
        /// 화면에 표시 중인 잡은 물고기 수
        /// </summary>
        private long _shownFish = -1;

        /// <summary>
        /// 일시정지 여부
        /// </summary>
        private bool _isPaused;

        /// <summary>
        /// 피버 타임 상태
        /// </summary>
        private FeverTime _fever;

        /// <summary>
        /// 피버 게이지 틀
        /// </summary>
        private VisualElement _feverGauge;

        /// <summary>
        /// 피버 게이지 채움
        /// </summary>
        private VisualElement _feverFill;

        /// <summary>
        /// 피버 게이지 문구
        /// </summary>
        private Label _feverLabel;

        /// <summary>
        /// 화면에 표시 중인 피버 게이지 비율
        /// </summary>
        private float _shownFever = -1f;

        /// <summary>
        /// 고양이 선택 버튼 클릭 이벤트
        /// </summary>
        public event Action SkinButtonClicked;

        private void Update()
        {
            if (_context == null) return;

            float dt = Time.unscaledDeltaTime;

            _popups.Tick(dt);
            TickToast(dt);
            TickCoinPulse(dt);
            TickFever();

            _refreshTimer += dt;
            if (_refreshTimer < RefreshInterval || !_isDirty) return;

            _refreshTimer = 0f;
            RefreshNow();
        }

        private void OnDestroy()
        {
            if (_isPaused)
            {
                Time.timeScale = 1f;
            }

            if (_context == null) return;

            _context.Changed -= MarkDirty;
            _context.Collection.Changed -= MarkCollectionDirty;
            _context.FishCaught -= OnFishCaught;
            if (_fever != null)
            {
                _fever.Started -= OnFeverStarted;
                _fever.Ended -= OnFeverEnded;
            }
        }

        public void Initialize(GameContext context, CatchService catchService, Camera targetCamera, ArtCatalog art,
            PanelSettings panelSettings, VisualTreeAsset layout, Font fontOverride)
        {
            _context = context;
            _camera = targetCamera;

            _root = CreateDocumentRoot(panelSettings, layout);
            StretchRoot(UiFont.Resolve(fontOverride));
            BindElements(art);

            context.Changed += MarkDirty;
            context.Collection.Changed += MarkCollectionDirty;
            context.FishCaught += OnFishCaught;
            catchService.BatchCaught += batch => _popups.Show(batch);

            RefreshNow();
        }

        private VisualElement CreateDocumentRoot(PanelSettings panelSettings, VisualTreeAsset layout)
        {
            GameObject documentObject = new("HUD Document");

            documentObject.SetActive(false);
            documentObject.transform.SetParent(transform, false);
            UIDocument document = documentObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings != null ? panelSettings : CreatePanelSettings();
            document.visualTreeAsset = layout != null ? layout : Resources.Load<VisualTreeAsset>(DefaultLayoutPath);
            documentObject.SetActive(true);
            return document.rootVisualElement;
        }

        private static PanelSettings CreatePanelSettings()
        {
            PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();

            settings.name = "Runtime HUD PanelSettings";
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = PanelReferenceResolution;
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = PanelMatch;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>(RuntimeThemePath);
            return settings;
        }

        private void StretchRoot(StyleFontDefinition font)
        {
            _root.pickingMode = PickingMode.Ignore;
            _root.style.position = Position.Absolute;
            _root.style.left = 0;
            _root.style.top = 0;
            _root.style.right = 0;
            _root.style.bottom = 0;
            _root.style.unityFontDefinition = font;
        }

        private void BindElements(ArtCatalog art)
        {
            ApplyIcons(art);
            QueryElements();
            RegisterButtons();
            CreateViews(art);
        }

        private void ApplyIcons(ArtCatalog art)
        {
            UiSprites.Apply(_root.Q("logo"), art, ArtCatalog.Keys.Logo);
            UiSprites.Apply(_root.Q("coin-icon"), art, ArtCatalog.Keys.CoinIcon);
            UiSprites.Apply(_root.Q("fish-icon"), art, ArtCatalog.Keys.FishIcon);
            UiSprites.Apply(_root.Q("book-icon"), art, ArtCatalog.Keys.BookIcon);
            UiSprites.Apply(_root.Q("sound-icon"), art, ArtCatalog.Keys.SoundIcon);
            UiSprites.Apply(_root.Q("pause-icon"), art, ArtCatalog.Keys.PauseIcon);
        }

        private void QueryElements()
        {
            _coinLabel = _root.Q<Label>("coin-label");
            _fishCountLabel = _root.Q<Label>("fish-count");
            _coinPill = _root.Q("coin-pill");
            _skinIcon = _root.Q("skin-icon");
            _feverGauge = _root.Q("fever-gauge");
            _feverFill = _root.Q("fever-fill");
            _feverLabel = _root.Q<Label>("fever-label");
            _toast = _root.Q<Label>("toast");
            _toast.style.opacity = 0f;
            _regionButton = _root.Q<Button>("region-button");
            _soundButton = _root.Q<Button>("sound-button");
            _pauseButton = _root.Q<Button>("pause-button");
            _modalLayer = _root.Q("modal-layer");
            _regionModal = _root.Q("region-modal");
            _collectionModal = _root.Q("collection-modal");
        }

        private void RegisterButtons()
        {
            _regionButton.clicked += () => OpenModal(_regionModal);
            _root.Q<Button>("book-button").clicked += () => OpenModal(_collectionModal);
            _root.Q<Button>("region-close").clicked += CloseModal;
            _root.Q<Button>("collection-close").clicked += CloseModal;
            _root.Q<Button>("account-button").clicked += () => ShowToast("회원가입은 서버 연동 후에 열린다냥!");
            _root.Q<Button>("skin-button").clicked += () => SkinButtonClicked?.Invoke();
            _soundButton.clicked += ToggleSound;
            _pauseButton.clicked += TogglePause;
            _modalLayer.RegisterCallback<PointerDownEvent>(CloseModalOnBackdropPress);
        }

        private void CreateViews(ArtCatalog art)
        {
            Sprite coinSprite = art != null ? art.Get(ArtCatalog.Keys.CoinIcon) : null;

            _regionList = new RegionBarView(_root.Q("region-list"), _context, CloseModal);
            _upgradeBar = new UpgradeCardBarView(_root.Q<ScrollView>("upgrade-bar"), _context, art, message => ShowToast(message));
            _collectionPanel = new CollectionPanelView(_root.Q<ScrollView>("collection-list"), _context, art);
            _popups = new CatchPopupLayer(_root.Q("popup-layer"), _camera, _coinPill, coinSprite, StartCoinPulse);
        }

        public void BindFever(FeverTime fever)
        {
            _fever = fever;
            fever.Started += OnFeverStarted;
            fever.Ended += OnFeverEnded;
        }

        private void OnFeverStarted()
        {
            string multiplier = _fever.ValueMultiplier.ToString("0.#");

            _feverGauge.AddToClassList(FeverActiveClass);
            _feverLabel.text = $"피버 타임! 포획 가치 ×{multiplier}";
            ShowToast($"피버 타임! 포획 가치 {multiplier}배다냥!");
        }

        private void OnFeverEnded()
        {
            _feverGauge.RemoveFromClassList(FeverActiveClass);
            _feverGauge.style.scale = new Scale(Vector3.one);
            _feverLabel.text = FeverChargingText;
        }

        private void TickFever()
        {
            if (_fever == null) return;

            if (_fever.IsActive)
            {
                float pulse = 1f + FeverPulseScale * Mathf.Abs(Mathf.Sin(Time.time * FeverPulseSpeed));
                _feverGauge.style.scale = new Scale(new Vector3(pulse, pulse, 1f));
            }

            float gauge = _fever.Gauge01;

            if (Mathf.Abs(gauge - _shownFever) < FeverRedrawEpsilon) return;

            _shownFever = gauge;
            _feverFill.style.width = Length.Percent(gauge * 100f);
        }

        // 등장 연출에서 HUD를 나타냄 (0: 숨김, 1: 평소)
        public void SetReveal(float amount)
        {
            float slide = (1f - amount) * RevealSlide;

            _root.style.visibility = amount > 0f ? Visibility.Visible : Visibility.Hidden;
            _root.style.opacity = amount;
            _root.Q("top-bar").style.translate = new Translate(0, -slide);
            _root.Q("upgrade-bar").style.translate = new Translate(0, slide);
        }

        public void SetSkinIcon(Sprite sprite)
        {
            _skinIcon.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground();
        }

        public void ShowToast(string message, float duration = ToastDuration)
        {
            _toast.text = message;
            _toast.style.opacity = 1f;
            _toastTimer = duration;
        }

        public bool IsPointerOverUi(Vector2 screenPosition)
        {
            IPanel panel = _root?.panel;
            if (panel == null) return false;

            Vector2 flippedPosition = new(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, flippedPosition);
            VisualElement picked = panel.Pick(panelPosition);

            return picked != null && picked != _root && picked != panel.visualTree;
        }

        private void TickToast(float dt)
        {
            if (_toastTimer <= 0f) return;

            _toastTimer -= dt;
            _toast.style.opacity = Mathf.Clamp01(_toastTimer / ToastFadeTime);
        }

        private void TickCoinPulse(float dt)
        {
            if (_coinPulse <= 0f) return;

            _coinPulse -= dt;
            float t = Mathf.Clamp01(_coinPulse / CoinPulseTime);
            float scale = 1f + CoinPulseScale * Mathf.Sin(t * Mathf.PI);

            _coinPill.style.scale = new Scale(Vector3.one * scale);
        }

        private void RefreshNow()
        {
            _isDirty = false;
            RefreshStats();
            UiText.SetIfChanged(_regionButton, _context.Regions.Current.name + "  ▾");
            _upgradeBar.Refresh();
            RefreshOpenModal();
        }

        private void RefreshStats()
        {
            double coins = _context.Currency.Coins;
            long fish = _context.Collection.TotalCaught;

            if (coins != _shownCoins)
            {
                _shownCoins = coins;
                _coinLabel.text = UiFormat.Coins(coins);
            }

            if (fish != _shownFish)
            {
                _shownFish = fish;
                _fishCountLabel.text = fish.ToString("N0");
            }
        }

        private void RefreshOpenModal()
        {
            if (IsOpen(_regionModal))
            {
                _regionList.Refresh();
            }

            if (_isCollectionDirty && IsOpen(_collectionModal))
            {
                _isCollectionDirty = false;
                _collectionPanel.Refresh();
            }
        }

        private bool IsOpen(VisualElement modal) =>
            _modalLayer.style.display == DisplayStyle.Flex && modal.style.display == DisplayStyle.Flex;

        private void OpenModal(VisualElement modal)
        {
            _regionModal.style.display = modal == _regionModal ? DisplayStyle.Flex : DisplayStyle.None;
            _collectionModal.style.display = modal == _collectionModal ? DisplayStyle.Flex : DisplayStyle.None;
            _modalLayer.style.display = DisplayStyle.Flex;
            _isCollectionDirty = true;
            MarkDirty();
        }

        private void CloseModal()
        {
            _modalLayer.style.display = DisplayStyle.None;
            _regionModal.style.display = DisplayStyle.None;
            _collectionModal.style.display = DisplayStyle.None;
        }

        private void ToggleSound()
        {
            AudioListener.pause = !AudioListener.pause;
            _soundButton.EnableInClassList(ToolButtonOffClass, AudioListener.pause);
        }

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
            _pauseButton.EnableInClassList(ToolButtonOnClass, _isPaused);

            if (_isPaused)
            {
                ShowToast("일시정지 중이다냥… (다시 누르면 계속)", float.PositiveInfinity);
            }
            else
            {
                _toastTimer = Mathf.Min(_toastTimer, ToastFadeTime);
            }
        }

        private void CloseModalOnBackdropPress(PointerDownEvent evt)
        {
            if (evt.target == _modalLayer)
            {
                CloseModal();
            }
        }

        private void StartCoinPulse() => _coinPulse = CoinPulseTime;

        private void MarkDirty() => _isDirty = true;

        private void MarkCollectionDirty() => _isCollectionDirty = true;

        private void OnFishCaught(CatchResult result)
        {
            if (_isPaused) return;

            if (result.IsNewSpecies)
            {
                ShowToast($"새로운 물고기 {result.Fish.name}을(를) 발견했다냥!");
            }
            else if (result.Rarity.rank >= ToastMinRank)
            {
                ShowToast($"{result.Rarity.name} 등급 {result.Fish.name}을(를) 잡았다냥!");
            }
        }
    }
}
