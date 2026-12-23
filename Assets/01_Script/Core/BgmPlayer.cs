using UnityEngine;

namespace SplashKitty.Core
{
    /// <summary>
    /// 배경 음악 재생. 곡이 바뀌면 지금 곡을 줄인 뒤 다음 곡을 키움
    /// </summary>
    public class BgmPlayer : MonoBehaviour
    {
        /// <summary>
        /// 배경 음악 리소스 폴더
        /// </summary>
        private const string ResourceFolder = "Bgm/";

        /// <summary>
        /// 다 커졌을 때 음량
        /// </summary>
        private const float Volume = .7f;

        /// <summary>
        /// 곡이 다 줄어드는 시간 (초). 풍덩 빠져 물에 잠기는 동안 끝남
        /// </summary>
        private const float FadeOutTime = 1.2f;

        /// <summary>
        /// 곡이 다 커지는 시간 (초)
        /// </summary>
        private const float FadeInTime = 2f;

        /// <summary>
        /// 로딩으로 프레임이 끊겨도 음량이 갑자기 튀지 않게 하는 한 프레임 최대 시간 (초)
        /// </summary>
        private const float MaxDeltaTime = 1f / 30f;

        /// <summary>
        /// 음악을 내는 소스
        /// </summary>
        private AudioSource _source;

        /// <summary>
        /// 들려줄 곡 (없으면 조용히 함)
        /// </summary>
        private AudioClip _target;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.volume = 0f;
        }

        /// <summary>
        /// 곡을 바꿈. 이미 나오는 곡이면 이어서 들려줌 (key가 비어 있으면 멈춤)
        /// </summary>
        public void Play(string key)
        {
            _target = string.IsNullOrEmpty(key) ? null : Resources.Load<AudioClip>(ResourceFolder + key);
            if (_target == null && !string.IsNullOrEmpty(key)) Debug.LogWarning($"[Bgm] 배경 음악 없음: {key}");
        }

        /// <summary>
        /// 지금 곡을 서서히 줄여 멈춤
        /// </summary>
        public void Stop() => _target = null;

        // 일시정지 중에도 음악은 이어지므로 게임 시간이 아닌 실제 시간으로 진행
        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);

            if (_source.clip == _target)
            {
                if (_target != null) FadeTo(Volume, dt / FadeInTime);
                return;
            }

            FadeTo(0f, dt / FadeOutTime);
            if (_source.volume > 0f) return;

            _source.Stop();
            _source.clip = _target;
            if (_target != null) _source.Play();
        }

        private void FadeTo(float volume, float step) =>
            _source.volume = Mathf.MoveTowards(_source.volume, volume, Volume * step);
    }
}
