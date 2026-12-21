using System;
using System.Threading;
using System.Threading.Tasks;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.InGame
{
    public class UserDataSaver
    {
        /// <summary>
        /// 유저 데이터 저장소
        /// </summary>
        private readonly IUserDataRepository _repository;

        /// <summary>
        /// 저장할 유저 데이터
        /// </summary>
        private readonly UserData _data;

        /// <summary>
        /// 자동 저장 주기 (초)
        /// </summary>
        private readonly float _autosaveInterval;

        /// <summary>
        /// 마지막 자동 저장 확인 후 지난 시간 (초)
        /// </summary>
        private float _saveTimer;

        /// <summary>
        /// 저장하지 않은 변경이 있는지 여부
        /// </summary>
        private bool _isDirty;

        /// <summary>
        /// 저장 중인지 여부
        /// </summary>
        private bool _isSaving;

        public UserDataSaver(IUserDataRepository repository, UserData data, float autosaveInterval)
        {
            _repository = repository;
            _data = data;
            _autosaveInterval = autosaveInterval;
        }

        public void MarkDirty() => _isDirty = true;

        public void TickAutosave(float unscaledDeltaTime)
        {
            _saveTimer += unscaledDeltaTime;
            if (_saveTimer < _autosaveInterval) return;

            _saveTimer = 0f;
            SaveIfDirty();
        }

        public void SaveIfDirty()
        {
            if (_isDirty)
            {
                _ = SaveAsync();
            }
        }

        public void SaveNow() => _ = SaveAsync();

        private async Task SaveAsync()
        {
            if (_isSaving) return;

            _isSaving = true;
            _isDirty = false;
            try
            {
                await _repository.SaveAsync(_data, CancellationToken.None);
            }
            catch (Exception e)
            {
                _isDirty = true;
                Debug.LogWarning($"[InGame] 저장 실패\n{e.Message}");
            }
            finally
            {
                _isSaving = false;
            }
        }
    }
}
