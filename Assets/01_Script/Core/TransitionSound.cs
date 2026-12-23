using UnityEngine;

namespace SplashKitty.Core
{
    /// <summary>
    /// 화면 전환 연출에 맞춰 한 번 나는 소리. 연출 도중 씬이 바뀌어도 끊기지 않고 이어짐
    /// </summary>
    public sealed class TransitionSound : MonoBehaviour
    {
        /// <summary>
        /// 풍덩 빠졌다가 물 밖으로 나오는 소리 (게임 시작, 연못 이동, 타이틀로 돌아가기)
        /// </summary>
        public const string Enter = "sfx_enter";

        /// <summary>
        /// 풍덩 빠져 잠기는 소리 (게임 종료)
        /// </summary>
        public const string Exit = "sfx_exit";

        /// <summary>
        /// 효과음 리소스 폴더
        /// </summary>
        private const string ResourceFolder = "Sfx/";

        /// <summary>
        /// 음량
        /// </summary>
        private const float Volume = .8f;

        /// <summary>
        /// 연출을 건너뛰었을 때 소리가 줄어드는 시간 (초)
        /// </summary>
        private const float FadeOutTime = .4f;

        /// <summary>
        /// 지금 나는 소리
        /// </summary>
        private static TransitionSound _current;

        /// <summary>
        /// 소리를 내는 소스
        /// </summary>
        private AudioSource _source;

        /// <summary>
        /// 소리가 끝날 때까지 남은 시간 (초)
        /// </summary>
        private float _left;

        /// <summary>
        /// 줄어드는 중인지 여부
        /// </summary>
        private bool _isFading;

        /// <summary>
        /// 연출이 시작될 때 처음부터 들려줌
        /// </summary>
        public static void Play(string key)
        {
            FadeOut();

            // 소리를 끈 채 재생하면 멈춰 있다가 나중에 소리를 켤 때 뒤늦게 나므로 아예 내지 않음
            if (AudioListener.pause) return;

            AudioClip clip = Resources.Load<AudioClip>(ResourceFolder + key);
            if (clip == null)
            {
                Debug.LogWarning($"[Sfx] 효과음 없음: {key}");
                return;
            }

            _current = new GameObject("TransitionSound").AddComponent<TransitionSound>();
            DontDestroyOnLoad(_current.gameObject);
            _current.Begin(clip);
        }

        /// <summary>
        /// 연출을 건너뛰면 남은 소리를 짧게 줄여 끝냄
        /// </summary>
        public static void FadeOut()
        {
            if (_current) _current._isFading = true;
        }

        private void Begin(AudioClip clip)
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.clip = clip;
            _source.volume = Volume;
            _left = clip.length;
            _source.Play();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            _left -= dt;
            if (_isFading) _source.volume = Mathf.MoveTowards(_source.volume, 0f, Volume * dt / FadeOutTime);
            if (_left <= 0f || _source.volume <= 0f) Destroy(gameObject);
        }
    }
}
