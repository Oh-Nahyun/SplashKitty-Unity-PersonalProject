using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.Network
{
    public enum SyncState
    {
        /// <summary>
        /// 서버와 맞춰짐 (또는 올리는 중)
        /// </summary>
        Online,

        /// <summary>
        /// 서버에 닿지 않아 기기에만 저장 중 (연결되면 자동으로 올림)
        /// </summary>
        Offline,

        /// <summary>
        /// 다른 기기가 먼저 저장해 올리기를 멈춤
        /// </summary>
        Conflict,

        /// <summary>
        /// 로그인이 만료돼 올리기를 멈춤
        /// </summary>
        Expired,
    }

    /// <summary>
    /// 기기에 먼저 저장하고 서버에는 뒤에서 올리는 계정 저장소
    /// </summary>
    public class SyncedUserDataRepository : IUserDataRepository
    {
        /// <summary>
        /// 연결이 끊긴 뒤 다시 올려 보는 주기 (초)
        /// </summary>
        private const float RetryInterval = 30f;

        /// <summary>
        /// 서버에 올리는 최소 간격 (초). 기기 저장이 잦아도 서버 요청은 늘지 않게 함
        /// </summary>
        private const float UploadInterval = 30f;

        [Serializable]
        private class SyncMeta
        {
            /// <summary>
            /// 이 기기가 마지막으로 맞춘 서버 저장 번호
            /// </summary>
            public int serverRevision;

            /// <summary>
            /// 서버에 아직 올리지 못한 변경이 있는지 여부
            /// </summary>
            public bool isPending;

            /// <summary>
            /// 마지막으로 올리려던 저장의 고유 번호 (응답을 못 받았을 때 내 저장인지 확인)
            /// </summary>
            public string uploadId;
        }

        /// <summary>
        /// 서버 유저 데이터 API
        /// </summary>
        private readonly IUserDataService _service;

        /// <summary>
        /// 기기 저장소
        /// </summary>
        private readonly LocalUserDataRepository _local;

        /// <summary>
        /// 동기화 상태 파일 경로
        /// </summary>
        private readonly string _metaPath;

        /// <summary>
        /// 동기화 상태
        /// </summary>
        private readonly SyncMeta _meta;

        /// <summary>
        /// 저장소를 닫을 때 업로드를 멈추는 토큰
        /// </summary>
        private readonly CancellationTokenSource _closing =
            CancellationTokenSource.CreateLinkedTokenSource(Application.exitCancellationToken);

        /// <summary>
        /// 아직 올리지 않은 최신 저장 내용
        /// </summary>
        private string _waitingJson;

        /// <summary>
        /// 진행 중인 업로드
        /// </summary>
        private Task _upload = Task.CompletedTask;

        /// <summary>
        /// 다음 업로드를 시작할 수 있는 시각 (초)
        /// </summary>
        private float _nextUploadTime;

        /// <summary>
        /// 저장소를 닫는 중인지 여부 (남은 변경을 기다리지 않고 바로 올림)
        /// </summary>
        private bool _isClosing;

        /// <summary>
        /// 동기화 상태
        /// </summary>
        public SyncState State { get; private set; } = SyncState.Online;

        /// <summary>
        /// 동기화 상태가 바뀔 때 이벤트
        /// </summary>
        public event Action<SyncState> StateChanged;

        /// <summary>
        /// 이 기기에 올리지 못한 변경이 있는지 여부
        /// </summary>
        public bool HasPendingChanges => _meta.isPending;

        public SyncedUserDataRepository(IUserDataService service, string userId)
        {
            // 서버가 준 ID를 파일 이름에 그대로 쓰지 않음
            string key = Hash128.Compute(userId).ToString();

            _service = service;
            _local = new LocalUserDataRepository($"userdata_{key}.json");
            _metaPath = SaveFolder.GetPath($"sync_{key}.json");
            _meta = ReadMeta();
        }

        public Task<UserData> LoadAsync(CancellationToken token) => _local.LoadAsync(token);

        public Task<ServerSave> FetchServerAsync(CancellationToken token) => _service.FetchAsync(token);

        /// <summary>
        /// 다른 기기에서 저장한 적이 없어 이 기기 기록을 그대로 올려도 되는지 여부
        /// </summary>
        public bool IsBasedOn(ServerSave server) => server.Revision == _meta.serverRevision
            || (!string.IsNullOrEmpty(server.SaveId) && server.SaveId == _meta.uploadId);

        /// <summary>
        /// 서버 기록을 이 기기로 가져옴
        /// </summary>
        public async Task AdoptServerAsync(ServerSave server, CancellationToken token)
        {
            await _local.SaveAsync(server.Data, token);
            _meta.serverRevision = server.Revision;
            _meta.isPending = false;
            WriteMeta();
        }

        /// <summary>
        /// 이 기기 기록을 최신으로 정하고 서버에 올림
        /// </summary>
        public Task KeepLocalAsync(ServerSave server, UserData data, CancellationToken token)
        {
            _meta.serverRevision = server.Revision;
            return SaveAsync(data, token);
        }

        public async Task SaveAsync(UserData data, CancellationToken token)
        {
            // 저장 직후 꺼져도 올릴 것이 있다는 표시가 남도록 먼저 기록
            if (!_meta.isPending)
            {
                _meta.isPending = true;
                WriteMeta();
            }

            await _local.SaveAsync(data, token);
            _waitingJson = JsonUtility.ToJson(data);
            if (_upload.IsCompleted && State != SyncState.Conflict && State != SyncState.Expired)
            {
                _upload = UploadAsync(_closing.Token);
            }
        }

        /// <summary>
        /// 올리기를 멈춤. 남은 변경은 기기에 저장돼 있어 다음 접속 때 올라감
        /// </summary>
        public async Task CloseAsync(float grace)
        {
            float end = Time.realtimeSinceStartup + grace;

            _isClosing = true;

            while (!_upload.IsCompleted && State == SyncState.Online && Time.realtimeSinceStartup < end)
            {
                await Awaitable.NextFrameAsync();
            }

            _closing.Cancel();
            await _upload;
        }

        private async Task UploadAsync(CancellationToken token)
        {
            try
            {
                while (_waitingJson != null)
                {
                    await WaitUploadTurnAsync(token);

                    string json = _waitingJson;

                    if (!await TryUploadAsync(json, token))
                    {
                        await ApiClient.WaitAsync(RetryInterval, token);
                        continue;
                    }

                    _nextUploadTime = Time.realtimeSinceStartup + UploadInterval;
                    if (!ReferenceEquals(json, _waitingJson)) continue;

                    _waitingJson = null;
                    _meta.isPending = false;
                    WriteMeta();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (ApiException e)
            {
                SetState(e.Error == ApiError.Conflict ? SyncState.Conflict : SyncState.Expired);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Network] 서버 저장 중 오류\n{e}");
                SetState(SyncState.Offline);
            }
        }

        private async Task WaitUploadTurnAsync(CancellationToken token)
        {
            while (!_isClosing && Time.realtimeSinceStartup < _nextUploadTime)
            {
                token.ThrowIfCancellationRequested();
                await Awaitable.NextFrameAsync();
            }
        }

        // 연결 문제면 false (나중에 다시 시도), 다시 보내도 소용없는 실패면 예외
        private async Task<bool> TryUploadAsync(string json, CancellationToken token)
        {
            string previousId = _meta.uploadId;

            _meta.uploadId = Guid.NewGuid().ToString("N");
            WriteMeta();
            try
            {
                try
                {
                    _meta.serverRevision = await _service.SaveAsync(_meta.serverRevision, _meta.uploadId, json, token);
                }
                catch (ApiException e) when (e.Error == ApiError.Conflict)
                {
                    // 지난번 저장이 서버에는 됐는데 응답만 못 받은 경우면 이어서 저장
                    ServerSave server = await _service.FetchAsync(token);
                    if (string.IsNullOrEmpty(previousId) || server.SaveId != previousId) throw;

                    _meta.serverRevision = await _service.SaveAsync(server.Revision, _meta.uploadId, json, token);
                }

                WriteMeta();
                SetState(SyncState.Online);
                return true;
            }
            catch (ApiException e) when (e.Error is not (ApiError.Conflict or ApiError.Unauthorized))
            {
                Debug.LogWarning($"[Network] 서버 저장 실패 → 기기에 보관 후 다시 시도 ({e.Error})");
                SetState(SyncState.Offline);
                return false;
            }
        }

        private void SetState(SyncState state)
        {
            if (state == State) return;

            State = state;
            StateChanged?.Invoke(state);
        }

        private SyncMeta ReadMeta()
        {
            try
            {
                if (File.Exists(_metaPath)) return JsonUtility.FromJson<SyncMeta>(File.ReadAllText(_metaPath)) ?? new SyncMeta();
            }
            catch (Exception e) when (e is IOException or ArgumentException)
            {
                Debug.LogWarning($"[Network] 동기화 상태를 읽지 못함\n{e.Message}");
            }

            return new SyncMeta();
        }

        private void WriteMeta() => File.WriteAllText(_metaPath, JsonUtility.ToJson(_meta));
    }
}
