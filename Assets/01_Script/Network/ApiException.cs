using System;

namespace SplashKitty.Network
{
    public enum ApiError
    {
        /// <summary>
        /// 연결 실패, 시간 초과
        /// </summary>
        Offline,

        /// <summary>
        /// 서버 점검 (503)
        /// </summary>
        Maintenance,

        /// <summary>
        /// 로그인 만료 또는 잘못된 계정 정보 (401)
        /// </summary>
        Unauthorized,

        /// <summary>
        /// 이미 있는 계정, 저장 충돌 (409)
        /// </summary>
        Conflict,

        /// <summary>
        /// 확인 메일의 링크를 아직 누르지 않은 계정
        /// </summary>
        EmailUnconfirmed,

        /// <summary>
        /// 그 밖의 잘못된 요청 (4xx)
        /// </summary>
        Rejected,

        /// <summary>
        /// 서버 오류, 읽을 수 없는 응답
        /// </summary>
        Server,
    }

    public class ApiException : Exception
    {
        /// <summary>
        /// 실패 종류
        /// </summary>
        public ApiError Error { get; }

        /// <summary>
        /// 서버가 알려 준 세부 실패 코드 (없으면 null)
        /// </summary>
        public string Code { get; }

        public ApiException(ApiError error, string message, string code = null) : base(message)
        {
            Error = error;
            Code = code;
        }
    }
}
