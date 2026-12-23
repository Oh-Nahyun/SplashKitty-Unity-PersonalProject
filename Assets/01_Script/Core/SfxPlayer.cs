using System.Collections.Generic;
using UnityEngine;

namespace SplashKitty.Core
{
    /// <summary>
    /// 짧은 효과음 재생. 여러 소리를 겹쳐 내고 씬이 바뀌어도 끊기지 않음
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        /// <summary>
        /// 버튼 클릭
        /// </summary>
        private const string Click = "sfx_click";

        /// <summary>
        /// 창 열기
        /// </summary>
        public const string Open = "sfx_open";

        /// <summary>
        /// 창 닫기
        /// </summary>
        public const string Close = "sfx_close";

        /// <summary>
        /// 안내 문구
        /// </summary>
        public const string Toast = "sfx_toast";

        /// <summary>
        /// 코인 부족, 조건 부족처럼 할 수 없는 일
        /// </summary>
        public const string Denied = "sfx_denied";

        /// <summary>
        /// 업그레이드 구매
        /// </summary>
        public const string Buy = "sfx_buy";

        /// <summary>
        /// 업그레이드 돌파
        /// </summary>
        public const string Breakthrough = "sfx_breakthrough";

        /// <summary>
        /// 새 연못 해금
        /// </summary>
        public const string Unlock = "sfx_unlock";

        /// <summary>
        /// 물고기를 여러 마리 한꺼번에 포획
        /// </summary>
        public const string CoinMany = "sfx_coin_many";

        /// <summary>
        /// 영웅 등급 포획
        /// </summary>
        public const string CatchRare = "sfx_catch_rare";

        /// <summary>
        /// 전설, 신화 등급 포획
        /// </summary>
        public const string CatchLegend = "sfx_catch_legend";

        /// <summary>
        /// 새로운 물고기 발견
        /// </summary>
        public const string Discover = "sfx_discover";

        /// <summary>
        /// 도감 보너스 달성
        /// </summary>
        public const string Collection = "sfx_collection";

        /// <summary>
        /// 공명 파동
        /// </summary>
        public const string Echo = "sfx_echo";

        /// <summary>
        /// 피버 시작
        /// </summary>
        public const string FeverStart = "sfx_fever_start";

        /// <summary>
        /// 피버 종료 (물에 빠졌다 떠올라 고개를 터는 연출에 맞춤)
        /// </summary>
        public const string FeverEnd = "sfx_fever_end";

        /// <summary>
        /// 튜브끼리 부딪힘
        /// </summary>
        public const string TubeBump = "sfx_tube_bump";

        /// <summary>
        /// 허탕 치고 앞발 털기
        /// </summary>
        public const string PawShake = "sfx_paw_shake";

        /// <summary>
        /// 고양이 울음 (타이틀 인사, 고양이 바꾸기)
        /// </summary>
        public const string Meow = "sfx_meow";

        /// <summary>
        /// 골골송 (일시정지 창이 열려 있는 동안 반복)
        /// </summary>
        public const string Purr = "sfx_purr";

        /// <summary>
        /// 메인 고양이의 찰박 소리
        /// </summary>
        public static readonly string[] Splashes = { "sfx_splash_1", "sfx_splash_2", "sfx_splash_3", "sfx_splash_4" };

        /// <summary>
        /// 동료 고양이의 작은 찰박 소리
        /// </summary>
        public static readonly string[] SmallSplashes = { "sfx_splash_small_1", "sfx_splash_small_2", "sfx_splash_small_3" };

        /// <summary>
        /// 포획 소리 (낮은 음부터 높은 음 순서)
        /// </summary>
        public static readonly string[] Catches =
            { "sfx_catch_1", "sfx_catch_2", "sfx_catch_3", "sfx_catch_4", "sfx_catch_5" };

        /// <summary>
        /// 효과음 리소스 폴더
        /// </summary>
        private const string ResourceFolder = "Sfx";

        /// <summary>
        /// 음량
        /// </summary>
        private const float Volume = .8f;

        /// <summary>
        /// 동시에 낼 수 있는 소리 수
        /// </summary>
        private const int VoiceCount = 16;

        /// <summary>
        /// 같은 소리를 다시 내기까지 최소 간격 (초)
        /// </summary>
        private const float DefaultInterval = .04f;

        /// <summary>
        /// 반복 소리가 커지고 줄어드는 시간 (초)
        /// </summary>
        private const float LoopFadeTime = .35f;

        /// <summary>
        /// 효과음을 내는 오브젝트
        /// </summary>
        private static SfxPlayer _instance;

        /// <summary>
        /// 이름별 효과음
        /// </summary>
        private readonly Dictionary<string, AudioClip> _clips = new();

        /// <summary>
        /// 이름별 마지막 재생 시각 (초)
        /// </summary>
        private readonly Dictionary<string, float> _playedAt = new();

        /// <summary>
        /// 소리를 내는 소스 목록
        /// </summary>
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];

        /// <summary>
        /// 반복 소리를 내는 소스
        /// </summary>
        private AudioSource _loop;

        /// <summary>
        /// 반복 소리를 내는 중인지 여부 (꺼지면 서서히 줄어듦)
        /// </summary>
        private bool _isLooping;

        /// <summary>
        /// 다음에 쓸 소스 순번
        /// </summary>
        private int _nextVoice;

        /// <summary>
        /// 마지막으로 UI 소리를 낸 소스
        /// </summary>
        private AudioSource _uiVoice;

        /// <summary>
        /// 마지막으로 UI 소리를 낸 프레임
        /// </summary>
        private int _uiFrame = -1;

        // 첫 소리에서 끊기지 않도록 게임을 켤 때 미리 불러옴
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (_instance) return;

            _instance = new GameObject("SfxPlayer").AddComponent<SfxPlayer>();
            DontDestroyOnLoad(_instance.gameObject);
        }

        private void Awake()
        {
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>(ResourceFolder))
            {
                _clips[clip.name] = clip;
            }

            for (int i = 0; i < VoiceCount; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }

            _loop = gameObject.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.loop = true;
            _loop.volume = 0f;
        }

        // 일시정지 중에도 이어지므로 게임 시간이 아닌 실제 시간으로 진행
        private void Update()
        {
            if (!_isLooping && !_loop.isPlaying) return;

            _loop.volume = Mathf.MoveTowards(_loop.volume, _isLooping ? Volume : 0f, Volume * Time.unscaledDeltaTime / LoopFadeTime);
            if (!_isLooping && _loop.volume <= 0f) _loop.Stop();
        }

        /// <summary>
        /// 소리를 냄. 같은 소리가 interval초 안에 이미 났거나 음소거 중이면 내지 않고 false를 돌려줌
        /// </summary>
        public static bool Play(string key, float volume = 1f, float pitch = 1f, float interval = DefaultInterval) =>
            _instance && _instance.PlayOrNull(key, volume, pitch, interval) != null;

        /// <summary>
        /// UI 소리를 냄. 한 번 누를 때 여러 소리가 겹치지 않도록 같은 프레임에 먼저 난 UI 소리를 대신함
        /// </summary>
        public static void PlayUi(string key)
        {
            if (_instance) _instance.ReplaceUi(key);
        }

        /// <summary>
        /// 클릭 소리를 냄. 누른 버튼에 전용 소리가 있으면 그 소리만 남김
        /// </summary>
        public static void PlayClick()
        {
            if (_instance && _instance._uiFrame != Time.frameCount) _instance.ReplaceUi(Click);
        }

        /// <summary>
        /// 멈출 때까지 되풀이하는 소리를 서서히 키움 (한 번에 하나만)
        /// </summary>
        public static void StartLoop(string key)
        {
            if (!_instance || !_instance._clips.TryGetValue(key, out AudioClip clip)) return;

            AudioSource loop = _instance._loop;

            _instance._isLooping = true;
            if (loop.isPlaying && loop.clip == clip) return;

            loop.clip = clip;
            loop.volume = 0f;
            loop.Play();
        }

        /// <summary>
        /// 되풀이하던 소리를 서서히 줄여 멈춤
        /// </summary>
        public static void StopLoop()
        {
            if (_instance) _instance._isLooping = false;
        }

        /// <summary>
        /// 한 번 나는 소리를 모두 끝냄. 음소거로 멈춘 소리가 나중에 소리를 켤 때 이어지지 않게 함
        /// </summary>
        public static void StopAll()
        {
            if (!_instance) return;

            foreach (AudioSource voice in _instance._voices) voice.Stop();
        }

        private void ReplaceUi(string key)
        {
            if (_uiFrame == Time.frameCount && _uiVoice) _uiVoice.Stop();

            _uiVoice = PlayOrNull(key, 1f, 1f, 0f);
            _uiFrame = Time.frameCount;
        }

        private AudioSource PlayOrNull(string key, float volume, float pitch, float interval)
        {
            // 소리를 끈 채 재생하면 멈춰 있다가 나중에 소리를 켤 때 뒤늦게 나므로 아예 내지 않음
            if (AudioListener.pause) return null;

            float now = Time.unscaledTime;
            if (_playedAt.TryGetValue(key, out float playedAt) && now - playedAt < interval) return null;

            if (!_clips.TryGetValue(key, out AudioClip clip))
            {
                Debug.LogWarning($"[Sfx] 효과음 없음: {key}");
                return null;
            }

            AudioSource voice = TakeVoice();

            _playedAt[key] = now;
            voice.clip = clip;
            voice.volume = Volume * volume;
            voice.pitch = pitch;
            voice.Play();
            return voice;
        }

        // 쉬는 소스를 먼저 쓰고, 없으면 가장 먼저 쓴 소스를 다시 씀
        private AudioSource TakeVoice()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                int index = (_nextVoice + i) % VoiceCount;
                if (_voices[index].isPlaying) continue;

                _nextVoice = (index + 1) % VoiceCount;
                return _voices[index];
            }

            AudioSource oldest = _voices[_nextVoice];

            _nextVoice = (_nextVoice + 1) % VoiceCount;
            return oldest;
        }
    }
}
