using System.IO;
using UnityEngine;

namespace SplashKitty.Data
{
    /// <summary>
    /// 저장 파일을 두는 폴더
    /// </summary>
    public static class SaveFolder
    {
        /// <summary>
        /// 웹에서 쓰는 고정 폴더. 유니티 기본 폴더는 게임 주소로 정해져, 새 버전을 올려 주소가 바뀌면 기록을 찾지 못함
        /// </summary>
        private const string WebFolder = "/idbfs/SplashKitty";

        public static string GetPath(string fileName)
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                return Path.Combine(Application.persistentDataPath, fileName);
            }

            Directory.CreateDirectory(WebFolder);
            return Path.Combine(WebFolder, fileName);
        }
    }
}
