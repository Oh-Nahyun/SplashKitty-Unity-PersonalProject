using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SplashKitty.Data
{
    public class LocalUserDataRepository : IUserDataRepository
    {
        /// <summary>
        /// 게스트 저장 파일 이름
        /// </summary>
        private const string GuestFileName = "userdata.json";

        /// <summary>
        /// 임시 저장 파일 확장자
        /// </summary>
        private const string TempExtension = ".tmp";

        /// <summary>
        /// 저장 시각 문자열 형식
        /// </summary>
        private const string SavedTimeFormat = "o";

        /// <summary>
        /// 저장 파일 전체 경로
        /// </summary>
        private readonly string _savePath;

        public LocalUserDataRepository(string fileName = GuestFileName)
        {
            _savePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public Task<UserData> LoadAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(_savePath)) return Task.FromResult<UserData>(null);

            string json = File.ReadAllText(_savePath);

            return Task.FromResult(JsonUtility.FromJson<UserData>(json));
        }

        public Task SaveAsync(UserData data, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            data.revision++;
            data.lastSavedUtc = DateTime.UtcNow.ToString(SavedTimeFormat);
            WriteViaTempFile(JsonUtility.ToJson(data));

            return Task.CompletedTask;
        }

        public static void DeleteSaveFile()
        {
            string path = Path.Combine(Application.persistentDataPath, GuestFileName);

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private void WriteViaTempFile(string json)
        {
            string path = _savePath;
            string tempPath = path + TempExtension;

            File.WriteAllText(tempPath, json);
            File.Copy(tempPath, path, true);
            File.Delete(tempPath);
        }
    }
}
