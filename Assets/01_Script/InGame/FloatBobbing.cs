using UnityEngine;

namespace SplashKitty.InGame
{
    public class FloatBobbing : MonoBehaviour
    {
        /// <summary>
        /// 위아래 흔들림 폭 (유닛)
        /// </summary>
        private const float Amplitude = 0.06f;

        /// <summary>
        /// 위아래 흔들림 빈도 (Hz)
        /// </summary>
        private const float Frequency = 0.8f;

        /// <summary>
        /// 좌우 흔들림 각도 (deg)
        /// </summary>
        private const float TiltDegrees = 2f;

        /// <summary>
        /// 이동 시작 때 진행 방향으로 기우는 각도 (deg)
        /// </summary>
        private const float LeanDegrees = 9f;

        /// <summary>
        /// 기울기가 목표로 따라가는 속도 (1/초)
        /// </summary>
        private const float LeanFollowSpeed = 18f;

        /// <summary>
        /// 이동 시간 하한 (초)
        /// </summary>
        private const float MinMoveDuration = 0.0001f;

        /// <summary>
        /// 흔들림 기준 위치
        /// </summary>
        private Vector3 _origin;

        /// <summary>
        /// 이동 시작 위치
        /// </summary>
        private Vector3 _moveFrom;

        /// <summary>
        /// 이동 목표 위치
        /// </summary>
        private Vector3 _moveTo;

        /// <summary>
        /// 이동 시작 뒤 지난 시간 (초)
        /// </summary>
        private float _moveTime;

        /// <summary>
        /// 이동에 걸리는 시간 (초)
        /// </summary>
        private float _moveDuration;

        /// <summary>
        /// 현재 진행 방향 기울기 (deg)
        /// </summary>
        private float _lean;

        /// <summary>
        /// 흔들림 기준 위치
        /// </summary>
        public Vector3 Origin => _origin;

        /// <summary>
        /// 이동 중 여부
        /// </summary>
        private bool IsMoving => _moveTime < _moveDuration;

        private void Update()
        {
            float targetLean = IsMoving ? AdvanceMove() : 0f;
            float wave = Time.time * Frequency * Mathf.PI * 2f;
            Vector3 bob = new(0f, Mathf.Sin(wave) * Amplitude, 0f);
            float tilt = Mathf.Sin(wave * 0.5f) * TiltDegrees;

            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-LeanFollowSpeed * Time.deltaTime));
            transform.SetPositionAndRotation(_origin + bob, Quaternion.Euler(0f, 0f, tilt + _lean));
        }

        public void SetOrigin(Vector3 origin)
        {
            _origin = origin;
            _moveTo = origin;
            _moveDuration = 0f;
            transform.position = origin;
        }

        public void MoveTo(Vector3 target, float duration)
        {
            _moveFrom = _origin;
            _moveTo = target;
            _moveTime = 0f;
            _moveDuration = Mathf.Max(MinMoveDuration, duration);
        }

        private float AdvanceMove()
        {
            _moveTime += Time.deltaTime;
            float t = Mathf.Clamp01(_moveTime / _moveDuration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float moveDirection = Mathf.Sign(_moveTo.x - _moveFrom.x);

            _origin = Vector3.LerpUnclamped(_moveFrom, _moveTo, eased);
            return -moveDirection * LeanDegrees * (1f - t);
        }
    }
}
