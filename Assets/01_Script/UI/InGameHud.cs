using System;
using SplashKitty.Core;
using SplashKitty.Data;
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
        /// 피버 타임 중 게이지 USS 클래스
        /// </summary>
        private const string FeverActiveClass = "fever-gauge--active";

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
        private const float FeverPulseScale = 0.025f;

        /// <summary>
        /// 피버 타임이 시작될 때 무작위로 나오는 고양이 대사
        /// </summary>
        private static readonly string[] FeverCheers =
        {
            "마구마구 잡아보자냥!",
            "물고기가 잔뜩이다냥!",
            "앞발이 멈추지 않는다냥!",
            "지금이 기회다냥!",
        };

        /// <summary>
        /// 등장할 때 상단 바와 카드 줄이 화면 밖에서 미끄러져 들어오는 거리 (px)
        /// </summary>
        private const float RevealSlide = 70f;

        /// <summary>
        /// 한 번 더 누르기를 기다리는 시간 (초)
        /// </summary>
        private const float ConfirmDuration = 3f;

        /// <summary>
        /// 한 번 더 누르기를 기다리는 버튼 USS 클래스
        /// </summary>
        private const string ArmedClass = "pause-choice--armed";

        /// <summary>
        /// 켜진 일시정지 버튼 USS 클래스
        /// </summary>
        private const string ToolButtonOnClass = "tool-button--on";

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
        /// 일시정지 창의 계정 안내 라벨
        /// </summary>
        private Label _accountLabel;

        /// <summary>
        /// 타이틀로 돌아가기 버튼
        /// </summary>
        private Button _titleButton;

        /// <summary>
        /// 게임 종료 버튼
        /// </summary>
        private Button _quitButton;

        /// <summary>
        /// 한 번 더 누르기를 기다리는 버튼 (없으면 null)
        /// </summary>
        private Button _armedButton;

        /// <summary>
        /// 기다리는 버튼의 원래 문구
        /// </summary>
        private string _armedButtonText;

        /// <summary>
        /// 한 번 더 누르기를 기다리는 기한 (초)
        /// </summary>
        private float _armedDeadline;

        /// <summary>
        /// 소리 켜기/끄기 버튼
        /// </summary>
        private Button _soundButton;

        /// <summary>
        /// 소리 버튼 아이콘, 음소거 여부에 따라 그림이 바뀜
        /// </summary>
        private VisualElement _soundIcon;

        /// <summary>
        /// 아이콘을 바꿔 끼울 때 쓰는 스프라이트 목록
        /// </summary>
        private ArtCatalog _art;

        /// <summary>
        /// 일시정지 버튼
        /// </summary>
        private Button _pauseButton;

        /// <summary>
        /// 일시정지 버튼 아이콘, 멈춘 동안에는 재생 그림으로 바뀜
        /// </summary>
        private VisualElement _pauseIcon;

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
        /// 일시정지 창
        /// </summary>
        private VisualElement _pauseModal;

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
        /// 등장 연출이 끝나 HUD가 다 나타났는지 여부
        /// </summary>
        private bool _isRevealed = true;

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
        /// 화면에 표시한 피버 타임까지 남은 포획 수
        /// </summary>
        private int _shownFeverCatches = -1;

        /// <summary>
        /// 지난 피버 타임에 나온 대사 순번
        /// </summary>
        private int _lastFeverCheer = -1;

        /// <summary>
        /// 고양이 선택 버튼 클릭 이벤트
        /// </summary>
        public event Action SkinButtonClicked;

        /// <summary>
        /// 다른 연못으로 이동하기 이벤트
        /// </summary>
        public event Action<RegionRow> RegionRequested;

        /// <summary>
        /// 타이틀로 돌아가기 이벤트
        /// </summary>
        public event Action TitleRequested;

        /// <summary>
        /// 게임 종료 이벤트
        /// </summary>
        public event Action QuitRequested;

        private void Update()
        {
            if (_context == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleEscape();
            }

            if (_armedButton != null && Time.unscaledTime >= _armedDeadline)
            {
                DisarmButton();
            }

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
                SfxPlayer.StopLoop();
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

            _root = UiDocumentFactory.Create(transform, "HUD Document", panelSettings,
                layout != null ? layout : Resources.Load<VisualTreeAsset>(DefaultLayoutPath), UiFont.Resolve(fontOverride));
            BindElements(art);

            context.Changed += MarkDirty;
            context.Collection.Changed += MarkCollectionDirty;
            context.FishCaught += OnFishCaught;
            catchService.BatchCaught += batch => _popups.Show(batch);

            RefreshNow();
        }

        private void BindElements(ArtCatalog art)
        {
            _art = art;
            ApplyIcons(art);
            QueryElements();
            RefreshSoundIcon();
            RefreshPauseIcon();
            RegisterButtons();
            CreateViews(art);
            _root.Query<Button>().ForEach(button => button.clicked += SfxPlayer.PlayClick);
        }

        private void ApplyIcons(ArtCatalog art)
        {
            UiSprites.Apply(_root.Q("logo"), art, ArtCatalog.Keys.Logo);
            UiSprites.Apply(_root.Q("coin-icon"), art, ArtCatalog.Keys.CoinIcon);
            UiSprites.Apply(_root.Q("fish-icon"), art, ArtCatalog.Keys.FishIcon);
            UiSprites.Apply(_root.Q("book-icon"), art, ArtCatalog.Keys.BookIcon);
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
            _soundIcon = _root.Q("sound-icon");
            _pauseButton = _root.Q<Button>("pause-button");
            _pauseIcon = _root.Q("pause-icon");
            _modalLayer = _root.Q("modal-layer");
            _regionModal = _root.Q("region-modal");
            _collectionModal = _root.Q("collection-modal");
            _pauseModal = _root.Q("pause-modal");
            _accountLabel = _root.Q<Label>("pause-account");
            _titleButton = _root.Q<Button>("title-button");
            _quitButton = _root.Q<Button>("quit-button");
            // 웹 페이지는 게임이 스스로 닫을 수 없어 종료 버튼을 숨김
            if (Application.platform == RuntimePlatform.WebGLPlayer) _quitButton.style.display = DisplayStyle.None;
        }

        private void RegisterButtons()
        {
            _regionButton.clicked += () => OpenModal(_regionModal);
            _root.Q<Button>("book-button").clicked += () => OpenModal(_collectionModal);
            _root.Q<Button>("region-close").clicked += CloseModal;
            _root.Q<Button>("collection-close").clicked += CloseModal;
            _root.Q<Button>("skin-button").clicked += () => SkinButtonClicked?.Invoke();
            _soundButton.clicked += ToggleSound;
            _pauseButton.clicked += () => OpenModal(_pauseModal);
            _root.Q<Button>("resume-button").clicked += CloseModal;
            _titleButton.clicked += () => ConfirmPress(_titleButton, () => TitleRequested?.Invoke());
            _quitButton.clicked += () => ConfirmPress(_quitButton, () => QuitRequested?.Invoke());
            _modalLayer.RegisterCallback<PointerDownEvent>(CloseModalOnBackdropPress);

            // 찰박 키(Space)가 마지막에 클릭한 버튼을 다시 누르지 않게 막음
            _root.RegisterCallback<NavigationSubmitEvent>(evt => evt.StopPropagation(), TrickleDown.TrickleDown);
        }

        private void CreateViews(ArtCatalog art)
        {
            Sprite coinSprite = art != null ? art.Get(ArtCatalog.Keys.CoinIcon) : null;

            _regionList = new RegionBarView(_root.Q("region-list"), _context, RequestRegion);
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
            _feverLabel.text = $"피버 타임! 포획 가치 {multiplier}배다냥!";
            ShowToast(PickFeverCheer());
        }

        // 같은 대사가 두 번 이어서 나오지 않게 지난 대사를 빼고 고름
        private string PickFeverCheer()
        {
            int pick = _lastFeverCheer < 0
                ? UnityEngine.Random.Range(0, FeverCheers.Length)
                : (_lastFeverCheer + UnityEngine.Random.Range(1, FeverCheers.Length)) % FeverCheers.Length;

            _lastFeverCheer = pick;
            return FeverCheers[pick];
        }

        private void OnFeverEnded()
        {
            _feverGauge.RemoveFromClassList(FeverActiveClass);
            _feverGauge.style.scale = new Scale(Vector3.one);
            // 남은 시간이 0에 가까워도 충전 문구로 바로 돌아오도록 다시 그림
            _shownFever = -1f;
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
            int catchesLeft = _fever.CatchesLeft;

            // 지역을 옮기면 채운 비율은 같아도 남은 수가 달라짐
            if (Mathf.Abs(gauge - _shownFever) < FeverRedrawEpsilon && catchesLeft == _shownFeverCatches) return;

            _shownFever = gauge;
            _shownFeverCatches = catchesLeft;
            _feverFill.style.width = Length.Percent(gauge * 100f);
            if (!_fever.IsActive)
            {
                _feverLabel.text = $"피버 타임까지 {catchesLeft}마리";
            }
        }

        // 등장 연출에서 HUD를 나타냄 (0: 숨김, 1: 평소)
        public void SetReveal(float amount)
        {
            float slide = (1f - amount) * RevealSlide;

            _isRevealed = amount >= 1f;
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
            UiText.SetIfChanged(_regionButton, _context.Regions.Current.name);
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
            // 연출로 HUD가 사라지거나 나타나는 중에는 창을 열지 않음
            if (!_isRevealed) return;

            _regionModal.style.display = modal == _regionModal ? DisplayStyle.Flex : DisplayStyle.None;
            _collectionModal.style.display = modal == _collectionModal ? DisplayStyle.Flex : DisplayStyle.None;
            _pauseModal.style.display = modal == _pauseModal ? DisplayStyle.Flex : DisplayStyle.None;
            _modalLayer.style.display = DisplayStyle.Flex;
            SetPaused(modal == _pauseModal);
            SfxPlayer.PlayUi(SfxPlayer.Open);
            _isCollectionDirty = true;
            MarkDirty();
        }

        private void CloseModal()
        {
            HideModal();
            SfxPlayer.PlayUi(SfxPlayer.Close);
        }

        private void HideModal()
        {
            _modalLayer.style.display = DisplayStyle.None;
            _regionModal.style.display = DisplayStyle.None;
            _collectionModal.style.display = DisplayStyle.None;
            _pauseModal.style.display = DisplayStyle.None;
            SetPaused(false);
        }

        private void RequestRegion(RegionRow region)
        {
            if (region.id == _context.Regions.Current.id)
            {
                CloseModal();
                return;
            }

            HideModal();
            RegionRequested?.Invoke(region);
        }

        // 열린 창이 있으면 닫고, 없으면 일시정지 창을 염
        private void HandleEscape()
        {
            if (IsOpen(_modalLayer))
            {
                CloseModal();
            }
            else
            {
                OpenModal(_pauseModal);
            }
        }

        // 서버가 없으면 계정 안내를 숨기고, 게스트면 타이틀 버튼을 로그인 안내로 바꿈
        public void SetAccount(string accountName, bool canLogin)
        {
            bool isGuest = accountName == null;

            _accountLabel.text = isGuest ? "게스트로 플레이 중이다냥" : $"{accountName} 님으로 플레이 중이다냥";
            _accountLabel.style.display = isGuest && !canLogin ? DisplayStyle.None : DisplayStyle.Flex;
            _titleButton.text = isGuest && canLogin ? "로그인하러 가기" : "타이틀로";
        }

        // 잘못 눌러 게임이 끊기지 않도록 같은 버튼을 두 번 눌러야 실행
        private void ConfirmPress(Button button, Action action)
        {
            bool isConfirmed = _armedButton == button;

            DisarmButton();
            if (isConfirmed)
            {
                HideModal();
                action();
                return;
            }

            _armedButton = button;
            _armedButtonText = button.text;
            _armedDeadline = Time.unscaledTime + ConfirmDuration;
            button.text = "한 번 더 눌러달라냥!";
            button.AddToClassList(ArmedClass);
        }

        private void DisarmButton()
        {
            if (_armedButton == null) return;

            _armedButton.text = _armedButtonText;
            _armedButton.RemoveFromClassList(ArmedClass);
            _armedButton = null;
        }

        private void ToggleSound()
        {
            AudioListener.pause = !AudioListener.pause;
            if (AudioListener.pause) SfxPlayer.StopAll();
            RefreshSoundIcon();
        }

        // 음소거는 씬이 바뀌어도 유지되므로 HUD를 만들 때도 현재 상태에 맞춤
        private void RefreshSoundIcon()
        {
            UiSprites.Apply(_soundIcon, _art, AudioListener.pause ? ArtCatalog.Keys.SoundOffIcon : ArtCatalog.Keys.SoundIcon);
        }

        // 일시정지 창이 열려 있는 동안만 게임을 멈춤
        private void SetPaused(bool isPaused)
        {
            DisarmButton();
            if (_isPaused == isPaused) return;

            _isPaused = isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            if (isPaused) SfxPlayer.StartLoop(SfxPlayer.Purr);
            else SfxPlayer.StopLoop();
            _pauseButton.EnableInClassList(ToolButtonOnClass, isPaused);
            RefreshPauseIcon();
        }

        private void RefreshPauseIcon()
        {
            UiSprites.Apply(_pauseIcon, _art, _isPaused ? ArtCatalog.Keys.PlayIcon : ArtCatalog.Keys.PauseIcon);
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
