using UnityEngine;

namespace SplashKitty.Core
{
    /// <summary>
    /// 게임 마우스 커서. 게임이 시작될 때 스스로 만들어져 모든 씬에서 유지되고, 누르는 동안 살짝 작아짐
    /// </summary>
    public sealed class GameCursor : MonoBehaviour
    {
        /// <summary>
        /// 평소 커서 이미지 리소스 경로
        /// </summary>
        private const string NormalPath = "Cursor/Cursor_Normal";

        /// <summary>
        /// 누를 때 커서 이미지 리소스 경로
        /// </summary>
        private const string PressedPath = "Cursor/Cursor_Pressed";

        /// <summary>
        /// 짧게 눌러도 누른 모양이 보이도록 유지하는 최소 시간 (초)
        /// </summary>
        private const float MinPressedTime = .12f;

        /// <summary>
        /// 실제로 클릭되는 화살표 끝 위치 (이미지 왼쪽 위 기준 픽셀)
        /// </summary>
        private static readonly Vector2 Hotspot = new(7f, 6f);

        /// <summary>
        /// 평소 커서 이미지
        /// </summary>
        private Texture2D _normal;

        /// <summary>
        /// 누를 때 커서 이미지
        /// </summary>
        private Texture2D _pressed;

        /// <summary>
        /// 누른 모양을 유지할 남은 시간 (초)
        /// </summary>
        private float _pressedLeft;

        /// <summary>
        /// 지금 누른 모양인지 여부
        /// </summary>
        private bool _isPressed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            Texture2D normal = Resources.Load<Texture2D>(NormalPath);
            Texture2D pressed = Resources.Load<Texture2D>(PressedPath);

            if (normal == null || pressed == null)
            {
                Debug.LogWarning("[Cursor] 커서 이미지 없음");
                return;
            }

            GameCursor cursor = new GameObject("GameCursor").AddComponent<GameCursor>();
            DontDestroyOnLoad(cursor.gameObject);
            cursor._normal = normal;
            cursor._pressed = pressed;
            cursor.Apply();
        }

        private void Update()
        {
            _pressedLeft -= Time.unscaledDeltaTime;
            if (Input.GetMouseButtonDown(0)) _pressedLeft = MinPressedTime;

            bool isPressed = _pressedLeft > 0f || Input.GetMouseButton(0);
            if (isPressed == _isPressed) return;

            _isPressed = isPressed;
            Apply();
        }

        private void OnDestroy() => Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        private void Apply() => Cursor.SetCursor(_isPressed ? _pressed : _normal, Hotspot, CursorMode.Auto);
    }
}
