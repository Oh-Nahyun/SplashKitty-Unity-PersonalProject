using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Core;
using SplashKitty.Data;
using SplashKitty.InGame;
using SplashKitty.Network;
using SplashKitty.OutGame;
using SplashKitty.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SplashKitty.Title
{
    /// <summary>
    /// 타이틀 진행: 서버 확인 → 기획 데이터 → 로그인 이어 하기 → 유저 데이터 → 인게임
    /// </summary>
    public class TitleBootstrap : MonoBehaviour
    {
        /// <summary>
        /// 연결이 안 될 때 서버를 다시 확인하는 주기 (초)
        /// </summary>
        private const float RecheckInterval = 30f;

        /// <summary>
        /// 인게임에서 돌아왔을 때 남은 저장이 올라가기를 기다리는 최대 시간 (초)
        /// </summary>
        private const float CloseGrace = 3f;

        /// <summary>
        /// 게임을 켠 뒤 고양이가 인사하기까지 시간 (초)
        /// </summary>
        private const float GreetDelay = .8f;

        /// <summary>
        /// 비밀번호 최소 길이
        /// </summary>
        private const int MinPasswordLength = 8;

        /// <summary>
        /// 이메일 형식 (이름@도메인.끝)
        /// </summary>
        private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$");

        /// <summary>
        /// 타이틀 화면
        /// </summary>
        private TitleView _view;

        /// <summary>
        /// 배경 연못
        /// </summary>
        private TitlePond _pond;

        /// <summary>
        /// 배경 음악
        /// </summary>
        private BgmPlayer _bgm;

        /// <summary>
        /// 화면 카메라
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// 서버 기능 묶음 (서버 주소가 없으면 null)
        /// </summary>
        private ServerServices _server;

        /// <summary>
        /// 불러온 기획 데이터
        /// </summary>
        private GameTables _tables;

        /// <summary>
        /// 서버 상태
        /// </summary>
        private ServerStatus _status;

        /// <summary>
        /// 다른 작업을 기다리는 중인지 여부
        /// </summary>
        private bool _isBusy;

        /// <summary>
        /// 마지막 서버 확인 뒤 지난 시간 (초)
        /// </summary>
        private float _recheckTimer;

        /// <summary>
        /// 로그인된 계정 (게스트면 null)
        /// </summary>
        private Account Account => _server?.Auth.Current;

        private async void Start()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                Debug.LogError("[Title] MainCamera 태그가 붙은 카메라가 없음");
                return;
            }

            // 인게임에서 돌아왔으면 데이터를 읽는 동안에도 물속이 이어져 보이도록 먼저 덮음
            SurfacingIntro intro = SurfacingIntro.BeginIfCarried(_camera);

            _server = ServerServices.GetOrNull();
            _tables = await new LocalTableProvider().LoadAsync(destroyCancellationToken);

            _pond = new GameObject("TitlePond").AddComponent<TitlePond>();
            _pond.Build(_camera, _tables);
            _bgm = new GameObject("Bgm").AddComponent<BgmPlayer>();
            _bgm.Play(_tables.Regions[0].bgm);
            _view = new GameObject("TitleView").AddComponent<TitleView>();
            _view.Build();
            _view.SetAlpha(1f);
            if (intro) intro.Rise(_pond.WaterColor, _view.SetAlpha, () => SfxPlayer.Play(SfxPlayer.Meow));
            else GreetAfterDelay();
            _view.StartClicked += () =>
            {
                if (_view.IsShown) Run(StartGameAsync);
            };
            _view.RetryClicked += () => Run(ConnectAsync);
            _view.LogoutClicked += Logout;
            _view.AuthRequested += OpenAuth;
            _view.AuthSubmitted += (signUp, email, password, confirm) =>
                Run(token => SubmitAuthAsync(signUp, email, password, confirm, token));

            Run(ConnectAsync);
        }

        private async void GreetAfterDelay()
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(GreetDelay, destroyCancellationToken);
                SfxPlayer.Play(SfxPlayer.Meow);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void Update()
        {
            if (_isBusy || _status is not (ServerStatus.Offline or ServerStatus.Maintenance)) return;

            _recheckTimer += Time.unscaledDeltaTime;
            if (_recheckTimer >= RecheckInterval) Run(ConnectAsync);
        }

        // 버튼을 연달아 눌러도 한 번에 하나만 처리
        private async void Run(Func<CancellationToken, Task> action)
        {
            if (_isBusy) return;

            _isBusy = true;
            try
            {
                await action(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogError($"[Title] 처리 중 오류\n{e}");
                await _view.AskAsync("문제가 생겼다냥", "잠시 후 다시 시도해달라냥.", "확인");
                ShowReady();
            }
            finally
            {
                _isBusy = false;
            }
        }

        private async Task ConnectAsync(CancellationToken token)
        {
            _view.ShowLoading("연못을 살펴보는 중이다냥...");
            await ClosePreviousSessionAsync();

            if (_server == null)
            {
                _status = ServerStatus.None;
                ShowReady();
                return;
            }

            _tables = await _server.Tables.LoadAsync(token);
            _status = ToStatus(_server.Tables.LastError);

            bool isExpired = false;

            try
            {
                await _server.Auth.RestoreAsync(_status == ServerStatus.Online, token);
            }
            catch (ApiException e)
            {
                isExpired = e.Error is ApiError.Unauthorized or ApiError.Rejected;
                if (!isExpired) _status = ToStatus(e);
            }

            _recheckTimer = 0f;
            ShowReady();
            if (isExpired) await TellExpiredAsync();
        }

        private static async Task ClosePreviousSessionAsync()
        {
            GameSession previous = GameSession.Current;

            GameSession.Current = null;
            if (previous?.Repository is SyncedUserDataRepository synced)
            {
                await synced.CloseAsync(CloseGrace);
            }
        }

        private static ServerStatus ToStatus(ApiException error)
        {
            if (error == null) return ServerStatus.Online;

            return error.Error == ApiError.Maintenance ? ServerStatus.Maintenance : ServerStatus.Offline;
        }

        private void ShowReady() => _view.ShowReady(Account?.DisplayName, _status);

        private Task TellExpiredAsync() => _view.AskAsync("다시 로그인해달라냥", "로그인한 지 오래돼서 만료됐다냥.", "확인");

        private void Logout()
        {
            if (_isBusy) return;

            _server.Auth.Logout();
            ShowReady();
        }

        private void OpenAuth(bool signUp)
        {
            if (_isBusy) return;

            if (_status == ServerStatus.Online)
            {
                _view.OpenAuth(signUp);
                return;
            }

            Run(_ => _view.AskAsync("서버에 연결할 수 없다냥",
                _status == ServerStatus.Maintenance
                    ? "지금은 점검 중이다냥. 끝나면 로그인할 수 있다냥."
                    : "인터넷 연결을 확인하고 '다시 연결'을 눌러달라냥.", "확인"));
        }

        private async Task SubmitAuthAsync(bool signUp, string email, string password, string confirm, CancellationToken token)
        {
            string problem = FindProblem(signUp, email, password, confirm);
            if (problem != null)
            {
                _view.ShowAuthError(problem);
                return;
            }

            _view.ShowAuthError(string.Empty);
            _view.SetAuthBusy(true);
            try
            {
                if (signUp) await _server.Auth.SignUpAsync(email, password, token);
                else await _server.Auth.LoginAsync(email, password, token);

                _view.CloseAuth();
                ShowReady();
            }
            catch (ApiException e)
            {
                _view.ShowAuthError(e.Error switch
                {
                    ApiError.Unauthorized => "이메일이나 비밀번호가 맞지 않다냥.",
                    ApiError.Conflict => "이미 가입한 이메일이다냥.",
                    ApiError.EmailUnconfirmed => "메일함에서 확인 링크를 누른 뒤 로그인해달라냥.",
                    ApiError.Maintenance => "지금은 서버 점검 중이다냥.",
                    ApiError.Offline => "서버에 연결할 수 없다냥. 인터넷 연결을 확인해달라냥.",
                    ApiError.Rejected => "이메일이나 비밀번호 형식을 다시 확인해달라냥.",
                    _ => "서버에 문제가 생겼다냥. 잠시 후 다시 시도해달라냥.",
                });
            }
            finally
            {
                _view.SetAuthBusy(false);
            }
        }

        private static string FindProblem(bool signUp, string email, string password, string confirm)
        {
            if (email.Length == 0 || password.Length == 0) return "이메일과 비밀번호를 입력해달라냥.";
            if (!EmailPattern.IsMatch(email)) return "이메일 형식이 맞지 않다냥. (예 : nyang@pond.com)";
            if (!signUp) return null;
            if (password.Length < MinPasswordLength) return $"비밀번호는 {MinPasswordLength}자 이상이다냥.";
            return password != confirm ? "비밀번호 확인이 서로 다르다냥." : null;
        }

        private async Task StartGameAsync(CancellationToken token)
        {
            _view.ShowLoading("물고기를 풀어놓는 중이다냥...");

            GameSession session = Account != null ? await PrepareAccountOrNullAsync(token) : await PrepareGuestAsync(token);
            if (session == null)
            {
                ShowReady();
                return;
            }

            GameSession.Current = session;

            AsyncOperation loading = SceneManager.LoadSceneAsync(GameSession.InGameScene);

            loading.allowSceneActivation = false;
            _bgm.Stop();
            TransitionSound.Play(TransitionSound.Enter);
            await DiveTransition.PlayAsync(_camera, _pond.WaterColor, _view.SetAlpha, token);
            loading.allowSceneActivation = true;
            await loading;
        }

        private async Task<GameSession> PrepareGuestAsync(CancellationToken token)
        {
            LocalUserDataRepository repository = new();
            UserData data = await LoadOrNullAsync(repository, token);

            return new GameSession(_tables, data ?? CreateNewData(), repository, null);
        }

        private UserData CreateNewData() => UserData.CreateNew(_tables.Regions[0].id);

        private async Task<GameSession> PrepareAccountOrNullAsync(CancellationToken token)
        {
            Account account = Account;
            SyncedUserDataRepository repository = new(_server.UserData, account.UserId);
            UserData local = await LoadOrNullAsync(repository, token);
            ServerSave server = null;

            // 오프라인인 것을 이미 알고 기기에 기록이 있으면 기다리지 않고 시작
            if (_status == ServerStatus.Online || local == null)
            {
                try
                {
                    server = await repository.FetchServerAsync(token);
                }
                catch (ApiException e)
                {
                    if (!await CanPlayOfflineAsync(e, local != null)) return null;
                }
            }

            UserData data = server == null ? local : await ResolveAsync(repository, local, server, token);

            return new GameSession(_tables, data, repository, account.DisplayName);
        }

        // 서버 기록을 확인하지 못했을 때: 기기에 이 계정 기록이 있을 때만 이어 함 (새로 시작하면 서버 기록과 충돌)
        private async Task<bool> CanPlayOfflineAsync(ApiException error, bool hasLocal)
        {
            if (error.Error is ApiError.Unauthorized or ApiError.Rejected)
            {
                _server.Auth.Logout();
                await TellExpiredAsync();
                return false;
            }

            _status = ToStatus(error);
            if (hasLocal)
            {
                return await _view.AskAsync("서버에 연결할 수 없다냥",
                    "이 기기에 남은 기록으로 시작할 수 있다냥.\n연결되면 자동으로 서버에 올린다냥.", "이대로 시작", "취소");
            }

            await _view.AskAsync("서버에 연결할 수 없다냥",
                "이 계정의 기록을 불러와야 시작할 수 있다냥.\n로그아웃하면 게스트로 먼저 놀 수 있다냥.", "확인");
            return false;
        }

        private async Task<UserData> ResolveAsync(SyncedUserDataRepository repository, UserData local, ServerSave server,
            CancellationToken token)
        {
            if (server.Data == null)
            {
                UserData first = local ?? await ChooseFirstDataAsync(token);

                await repository.KeepLocalAsync(server, first, token);
                return first;
            }

            bool keepLocal = local != null && repository.HasPendingChanges
                && (repository.IsBasedOn(server) || await AskKeepLocalAsync(local, server.Data));

            if (keepLocal)
            {
                await repository.KeepLocalAsync(server, local, token);
                return local;
            }

            await repository.AdoptServerAsync(server, token);
            return server.Data;
        }

        // 새 계정이면 게스트로 키운 기록을 옮길지 물어봄 (게스트 기록은 그대로 남음)
        private async Task<UserData> ChooseFirstDataAsync(CancellationToken token)
        {
            UserData guest = await LoadOrNullAsync(new LocalUserDataRepository(), token);

            if (guest == null || guest.collection.Count == 0) return CreateNewData();

            bool move = await _view.AskAsync("게스트 기록을 옮길까냥?",
                $"게스트로 키운 연못이 있다냥.\n{Describe(guest)}", "기록 옮기기", "처음부터 시작");

            return move ? guest : CreateNewData();
        }

        // 더 많이 키운 쪽을 강조 버튼으로 추천
        private async Task<bool> AskKeepLocalAsync(UserData local, UserData server)
        {
            bool isLocalAhead = local.runTotalCoins >= server.runTotalCoins;
            string recommended = isLocalAhead ? "이 기기 기록" : "서버 기록";
            string other = isLocalAhead ? "서버 기록" : "이 기기 기록";
            bool choseRecommended = await _view.AskAsync("어느 연못을 이어 할까냥?",
                "다른 기기에서 놀았던 기록이 있다냥.\n고르지 않은 쪽은 사라진다냥!\n\n"
                + $"이 기기 : {Describe(local)}\n서버 : {Describe(server)}", recommended + " (추천)", other);

            return choseRecommended == isLocalAhead;
        }

        private string Describe(UserData data)
        {
            string region = _tables.GetRegion(data.currentRegionId)?.name ?? data.currentRegionId;

            return $"{region} · 코인 {UiFormat.Coins(data.coins)} · 도감 {data.collection.Count}종";
        }

        private static async Task<UserData> LoadOrNullAsync(IUserDataRepository repository, CancellationToken token)
        {
            try
            {
                return await repository.LoadAsync(token);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Debug.LogWarning($"[Title] 기기 기록을 읽지 못함\n{e.Message}");
                return null;
            }
        }
    }
}
