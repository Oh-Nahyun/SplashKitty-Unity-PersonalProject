using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.OutGame
{
    /// <summary>
    /// 타이틀에서 준비해 인게임으로 넘기는 플레이 정보
    /// </summary>
    public class GameSession
    {
        /// <summary>
        /// 타이틀 씬 이름
        /// </summary>
        public const string TitleScene = "TitleScene";

        /// <summary>
        /// 인게임 씬 이름
        /// </summary>
        public const string InGameScene = "InGameScene";

        /// <summary>
        /// 지금 플레이 중인 정보 (타이틀을 거치지 않았으면 null)
        /// </summary>
        public static GameSession Current { get; set; }

        /// <summary>
        /// 기획 데이터
        /// </summary>
        public GameTables Tables { get; }

        /// <summary>
        /// 유저 데이터
        /// </summary>
        public UserData Data { get; }

        /// <summary>
        /// 유저 데이터 저장소
        /// </summary>
        public IUserDataRepository Repository { get; }

        /// <summary>
        /// 계정 이름 (게스트면 null)
        /// </summary>
        public string AccountName { get; }

        public GameSession(GameTables tables, UserData data, IUserDataRepository repository, string accountName)
        {
            Tables = tables;
            Data = data;
            Repository = repository;
            AccountName = accountName;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;
    }
}
