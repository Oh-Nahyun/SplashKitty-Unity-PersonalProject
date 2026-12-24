using System;
using System.Threading.Tasks;
using SplashKitty.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace SplashKitty.UI
{
    public enum ServerStatus
    {
        /// <summary>
        /// 서버 주소가 없음 (게스트 전용)
        /// </summary>
        None,

        /// <summary>
        /// 연결됨
        /// </summary>
        Online,

        /// <summary>
        /// 연결할 수 없음
        /// </summary>
        Offline,

        /// <summary>
        /// 점검 중
        /// </summary>
        Maintenance,
    }

    /// <summary>
    /// 타이틀 화면 표시와 입력 전달 (서버 처리는 TitleBootstrap 담당)
    /// </summary>
    public class TitleView : MonoBehaviour
    {
        /// <summary>
        /// 타이틀 레이아웃 Resources 경로
        /// </summary>
        private const string LayoutPath = "UI/Title";

        /// <summary>
        /// 연결된 상태 점 USS 클래스
        /// </summary>
        private const string DotOnlineClass = "server-dot--online";

        /// <summary>
        /// 연결 문제 상태 점 USS 클래스
        /// </summary>
        private const string DotWarningClass = "server-dot--warning";

        /// <summary>
        /// 로고가 물에 뜬 듯 오르내리는 거리 (px)
        /// </summary>
        private const float LogoBob = 8f;

        /// <summary>
        /// 로고가 기우는 각도 (도)
        /// </summary>
        private const float LogoTilt = 1.2f;

        /// <summary>
        /// 로고가 흔들리는 속도
        /// </summary>
        private const float LogoSpeed = 1.6f;

        private VisualElement _root, _logo, _actions, _accountRow, _statusBox, _dot, _authLayer, _confirmRow, _dialogLayer;
        private Label _greeting, _accountHint, _statusLabel, _authTitle, _authError, _dialogTitle, _dialogBody;
        private Button _start, _login, _signUp, _logout, _retry, _authSubmit, _authSwitch, _dialogPrimary, _dialogSecondary;
        private TextField _email, _password, _confirm;

        /// <summary>
        /// 로그인 창이 회원가입 모드인지 여부
        /// </summary>
        private bool _isSignUp;

        /// <summary>
        /// 안내 창에서 고르기를 기다리는 작업
        /// </summary>
        private TaskCompletionSource<bool> _dialog;

        public event Action StartClicked;
        public event Action LogoutClicked;
        public event Action RetryClicked;

        /// <summary>
        /// 로그인, 회원가입 버튼 클릭 (회원가입이면 true)
        /// </summary>
        public event Action<bool> AuthRequested;

        /// <summary>
        /// 계정 정보 제출 (회원가입 여부, 이메일, 비밀번호, 비밀번호 확인)
        /// </summary>
        public event Action<bool, string, string, string> AuthSubmitted;

        public void Build()
        {
            _root = UiDocumentFactory.Create(transform, "Title Document", null,
                Resources.Load<VisualTreeAsset>(LayoutPath), UiFont.Resolve(null));
            _logo = _root.Q("title-logo");
            _actions = _root.Q("title-actions");
            _greeting = _root.Q<Label>("greeting");
            _accountRow = _root.Q("account-row");
            _accountHint = _root.Q<Label>("account-hint");
            _statusBox = _root.Q("server-status");
            _statusLabel = _root.Q<Label>("server-label");
            _dot = _root.Q("server-dot");
            _start = _root.Q<Button>("start-button");
            _login = _root.Q<Button>("login-button");
            _signUp = _root.Q<Button>("signup-button");
            _logout = _root.Q<Button>("logout-button");
            _retry = _root.Q<Button>("retry-button");
            _root.Q<Label>("version").text = "v" + Application.version;
            UiSprites.Apply(_logo, Resources.Load<ArtCatalog>(ArtCatalog.ResourcePath), ArtCatalog.Keys.Logo);
            BindAuth();
            BindDialog();

            _start.clicked += () => StartClicked?.Invoke();
            _login.clicked += () => AuthRequested?.Invoke(false);
            _signUp.clicked += () => AuthRequested?.Invoke(true);
            _logout.clicked += () => LogoutClicked?.Invoke();
            _retry.clicked += () => RetryClicked?.Invoke();
            _root.Query<Button>().ForEach(button => button.clicked += SfxPlayer.PlayClick);
        }

        private void BindAuth()
        {
            _authLayer = _root.Q("auth-layer");
            _authTitle = _root.Q<Label>("auth-title");
            _authError = _root.Q<Label>("auth-error");
            _authSubmit = _root.Q<Button>("auth-submit");
            _authSwitch = _root.Q<Button>("auth-switch");
            _confirmRow = _root.Q("auth-confirm-row");
            _email = _root.Q<TextField>("auth-email");
            _password = _root.Q<TextField>("auth-password");
            _confirm = _root.Q<TextField>("auth-confirm");

            _root.Q<Button>("auth-close").clicked += CloseAuth;
            _authSubmit.clicked += SubmitAuth;
            _authSwitch.clicked += () => OpenAuth(!_isSignUp);
            _email.RegisterCallback<KeyDownEvent>(OnFieldKeyDown, TrickleDown.TrickleDown);
            _password.RegisterCallback<KeyDownEvent>(OnFieldKeyDown, TrickleDown.TrickleDown);
            _confirm.RegisterCallback<KeyDownEvent>(OnFieldKeyDown, TrickleDown.TrickleDown);
        }

        private void OnFieldKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode is KeyCode.Return or KeyCode.KeypadEnter) SubmitAuth();
        }

        private void BindDialog()
        {
            _dialogLayer = _root.Q("dialog-layer");
            _dialogTitle = _root.Q<Label>("dialog-title");
            _dialogBody = _root.Q<Label>("dialog-body");
            _dialogPrimary = _root.Q<Button>("dialog-primary");
            _dialogSecondary = _root.Q<Button>("dialog-secondary");
            _dialogPrimary.clicked += () => CloseDialog(true);
            _dialogSecondary.clicked += () => CloseDialog(false);
        }

        private void Update()
        {
            if (_logo == null) return;

            // 입력 칸을 고르지 않은 상태에서도 닫히도록 창이 아닌 화면 전체에서 확인
            if (Input.GetKeyDown(KeyCode.Escape) && _authLayer.resolvedStyle.display == DisplayStyle.Flex) CloseAuth();

            float t = Time.unscaledTime * LogoSpeed;

            _logo.style.translate = new Translate(0, Mathf.Sin(t) * LogoBob);
            _logo.style.rotate = new Rotate(Mathf.Sin(t * .7f + 1) * LogoTilt);
        }

        /// <summary>
        /// 기다리는 동안 버튼을 숨기고 안내 문구만 표시
        /// </summary>
        public void ShowLoading(string message)
        {
            _greeting.text = message;
            _actions.style.visibility = Visibility.Hidden;
            _retry.SetEnabled(false);
        }

        /// <summary>
        /// 시작할 수 있는 상태를 표시 (게스트면 accountName은 null)
        /// </summary>
        public void ShowReady(string accountName, ServerStatus status)
        {
            bool hasAccount = accountName != null;
            bool canLogin = !hasAccount && status != ServerStatus.None;

            _greeting.text = hasAccount ? $"{accountName} 집사, 어서 오라냥!" : string.Empty;
            _start.text = canLogin ? "게스트로 풍덩!" : "연못으로 풍덩!";
            Show(_accountRow, canLogin);
            Show(_accountHint, canLogin);
            Show(_logout, hasAccount);
            _actions.style.visibility = Visibility.Visible;
            _retry.SetEnabled(true);
            ShowStatus(status);
        }

        private void ShowStatus(ServerStatus status)
        {
            bool isWarning = status is ServerStatus.Offline or ServerStatus.Maintenance;

            Show(_statusBox, status != ServerStatus.None);
            Show(_retry, isWarning);
            _dot.EnableInClassList(DotOnlineClass, status == ServerStatus.Online);
            _dot.EnableInClassList(DotWarningClass, isWarning);
            _statusLabel.text = status switch
            {
                ServerStatus.Online => "서버 연결됨",
                ServerStatus.Maintenance => "서버 점검 중",
                _ => "오프라인",
            };
        }

        public void OpenAuth(bool signUp)
        {
            _isSignUp = signUp;
            _authTitle.text = signUp ? "회원가입" : "로그인";
            _authSubmit.text = signUp ? "회원가입하기" : "로그인하기";
            _authSwitch.text = signUp ? "이미 계정이 있다면 로그인해달라냥!" : "처음이라면 회원가입해달라냥!";
            _password.value = _confirm.value = string.Empty;
            Show(_confirmRow, signUp);
            ShowAuthError(string.Empty);
            SetAuthBusy(false);
            if (_authLayer.resolvedStyle.display == DisplayStyle.None) SfxPlayer.PlayUi(SfxPlayer.Open);
            Show(_authLayer, true);

            // 휴대폰은 칸을 직접 눌러야 키보드가 뜨는데, 미리 골라 두면 눌러도 뜨지 않음
            if (!Application.isMobilePlatform) _email.Focus();
        }

        public void CloseAuth()
        {
            _password.value = _confirm.value = string.Empty;
            Show(_authLayer, false);
            SfxPlayer.PlayUi(SfxPlayer.Close);
        }

        public void ShowAuthError(string message)
        {
            _authError.text = message;
            if (message.Length > 0) SfxPlayer.PlayUi(SfxPlayer.Denied);
        }

        public void SetAuthBusy(bool isBusy)
        {
            _authSubmit.SetEnabled(!isBusy);
            _authSwitch.SetEnabled(!isBusy);
        }

        private void SubmitAuth()
        {
            if (!_authSubmit.enabledSelf) return;

            AuthSubmitted?.Invoke(_isSignUp, _email.value.Trim(), _password.value, _confirm.value);
        }

        /// <summary>
        /// 안내 창을 띄우고 고른 결과를 돌려줌 (강조 버튼이면 true). secondary가 null이면 확인만 받음
        /// </summary>
        public Task<bool> AskAsync(string title, string body, string primary, string secondary = null)
        {
            _dialogTitle.text = title;
            _dialogBody.text = body;
            _dialogPrimary.text = primary;
            _dialogSecondary.text = secondary ?? string.Empty;
            Show(_dialogSecondary, secondary != null);
            Show(_dialogLayer, true);
            SfxPlayer.PlayUi(SfxPlayer.Open);
            _dialog = new TaskCompletionSource<bool>();
            return _dialog.Task;
        }

        private void CloseDialog(bool result)
        {
            Show(_dialogLayer, false);
            SfxPlayer.PlayUi(SfxPlayer.Close);
            _dialog?.TrySetResult(result);
        }

        /// <summary>
        /// 화면이 다 나타나 버튼을 누를 수 있는지 여부
        /// </summary>
        public bool IsShown => _root.style.opacity.value >= 1f;

        /// <summary>
        /// 연못으로 들어가거나 돌아올 때 화면 전체의 투명도를 바꿈
        /// </summary>
        public void SetAlpha(float alpha)
        {
            _root.style.opacity = alpha;
            _root.style.visibility = alpha > 0 ? Visibility.Visible : Visibility.Hidden;
        }

        private static void Show(VisualElement element, bool isVisible) =>
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
