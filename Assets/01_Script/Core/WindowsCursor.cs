#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using AOT;
using UnityEngine;

namespace SplashKitty.Core
{
    /// <summary>
    /// 원하는 크기로 보이는 윈도우 커서. Unity의 커서는 윈도우 커서 크기(배율 100%에서 32픽셀)로 줄어들므로 직접 만들고, 게임 창이 커서를 정할 때 Unity보다 먼저 답함
    /// </summary>
    internal static class WindowsCursor
    {
        private const string WindowClass = "UnityWndClass";
        private const int WindowProcedure = -4;
        private const uint CloseMessage = 0x10;
        private const uint SetCursorMessage = 0x20;

        /// <summary>
        /// 마우스가 테두리와 제목 표시줄이 아닌 게임 화면 위에 있음을 뜻하는 값
        /// </summary>
        private const int ClientArea = 1;

        /// <summary>
        /// 커서 한 변의 최소, 최대 크기 (픽셀)
        /// </summary>
        private const int MinSize = 24, MaxSize = 256;

        /// <summary>
        /// 크기를 바꿀 때 한 픽셀을 나눠 읽는 가로, 세로 횟수
        /// </summary>
        private const int SampleCount = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct IconInfo
        {
            /// <summary>
            /// 0이면 커서, 1이면 아이콘
            /// </summary>
            public int IsIcon;

            public int HotspotX;
            public int HotspotY;
            public IntPtr Mask;
            public IntPtr Color;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        private delegate bool WindowCallback(IntPtr window, IntPtr data);

        private delegate IntPtr Procedure(IntPtr window, uint message, IntPtr wide, IntPtr data);

        [DllImport("user32.dll")] private static extern IntPtr CreateIconIndirect(ref IconInfo info);
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] private static extern IntPtr GetCursor();
        [DllImport("user32.dll")] private static extern IntPtr SetCursor(IntPtr cursor);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
        [DllImport("user32.dll")] private static extern IntPtr CallWindowProcW(IntPtr procedure, IntPtr window, uint message, IntPtr wide, IntPtr data);
        [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, WindowCallback callback, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr window, StringBuilder name, int size);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("gdi32.dll")] private static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bits, byte[] pixels);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr target);

        /// <summary>
        /// 창이 호출하는 동안 메모리에서 지워지지 않도록 붙잡아 둠
        /// </summary>
        private static readonly Procedure Hook = OnMessage;

        /// <summary>
        /// 이미지마다 지금 크기로 만들어 둔 커서
        /// </summary>
        private static readonly Dictionary<Texture2D, IntPtr> Cursors = new();

        private static IntPtr _window;

        /// <summary>
        /// 원래 창의 처리 함수
        /// </summary>
        private static IntPtr _original;

        /// <summary>
        /// 지금 보여야 하는 커서
        /// </summary>
        private static IntPtr _current;

        /// <summary>
        /// 만들어 둔 커서의 크기 배율
        /// </summary>
        private static float _scale;

        /// <summary>
        /// 마우스가 게임 화면 위에 있는지 여부
        /// </summary>
        private static bool _isOver;

        /// <summary>
        /// 이미지를 배율만큼 키우거나 줄여 커서로 보여 줌. 창을 아직 찾지 못했거나 커서를 만들지 못했으면 false
        /// </summary>
        public static bool Show(Texture2D image, Vector2 hotspot, float scale)
        {
            if (_window == IntPtr.Zero) EnumThreadWindows(GetCurrentThreadId(), FindWindow, IntPtr.Zero);
            if (_window == IntPtr.Zero) return false;

            // 보이고 있는 커서를 지우지 않도록, 예전 크기의 커서는 새 커서로 바꾼 다음에 지움
            List<IntPtr> old = null;
            if (!Mathf.Approximately(_scale, scale))
            {
                old = new List<IntPtr>(Cursors.Values);
                Cursors.Clear();
                _scale = scale;
            }

            if (!Cursors.TryGetValue(image, out IntPtr cursor))
            {
                cursor = Create(image, hotspot, scale);
                Cursors[image] = cursor;
            }

            _current = cursor;
            if (cursor != IntPtr.Zero && _original == IntPtr.Zero)
                _original = SetWindowLongPtr(_window, WindowProcedure, Marshal.GetFunctionPointerForDelegate(Hook));
            Keep();
            if (old != null)
                foreach (IntPtr unused in old) DestroyIcon(unused);
            return cursor != IntPtr.Zero;
        }

        /// <summary>
        /// Unity가 자기 커서로 바꿔 놓았으면 되돌림
        /// </summary>
        public static void Keep()
        {
            if (!_isOver || _current == IntPtr.Zero || GetCursor() == _current) return;

            // 창 밖으로 나간 뒤에는 다른 창의 커서를 건드리지 않음
            if (GetCursorPos(out Point point) && WindowFromPoint(point) == _window) SetCursor(_current);
            else _isOver = false;
        }

        /// <summary>
        /// 게임 창을 원래대로 돌려놓고 커서를 지움. 게임이 정리된 뒤에 창이 이 코드를 부르면 오류가 나므로, 종료가 시작될 때 호출해야 함
        /// </summary>
        public static void Release()
        {
            if (_original != IntPtr.Zero) SetWindowLongPtr(_window, WindowProcedure, _original);
            _original = _window = _current = IntPtr.Zero;
            _isOver = false;
            _scale = 0;

            foreach (IntPtr cursor in Cursors.Values) DestroyIcon(cursor);
            Cursors.Clear();
        }

        [MonoPInvokeCallback(typeof(Procedure))]
        private static IntPtr OnMessage(IntPtr window, uint message, IntPtr wide, IntPtr data)
        {
            if (message == CloseMessage)
            {
                // 원래 함수에 넘기면 이 함수가 끝나기 전에 게임이 정리되어 오류가 나므로, 프레임이 끝난 뒤에 종료함
                Application.Quit();
                return IntPtr.Zero;
            }

            if (message == SetCursorMessage)
            {
                _isOver = (data.ToInt64() & 0xFFFF) == ClientArea;
                if (_isOver && _current != IntPtr.Zero)
                {
                    SetCursor(_current);
                    return new IntPtr(1);
                }
            }

            IntPtr result = CallWindowProcW(_original, window, message, wide, data);
            Keep();
            return result;
        }

        [MonoPInvokeCallback(typeof(WindowCallback))]
        private static bool FindWindow(IntPtr window, IntPtr data)
        {
            var name = new StringBuilder(64);
            GetClassNameW(window, name, name.Capacity);
            if (name.ToString() != WindowClass) return true;

            _window = window;
            return false;
        }

        /// <summary>
        /// 커서를 만듦. 만들지 못하면 0
        /// </summary>
        private static IntPtr Create(Texture2D image, Vector2 hotspot, float scale)
        {
            int size = Mathf.Clamp(Mathf.RoundToInt(image.width * scale), MinSize, MaxSize);
            float ratio = (float)size / image.width;

            // 투명도는 색 비트맵의 알파를 쓰므로 마스크는 비워 둠 (한 줄은 2바이트 단위)
            var info = new IconInfo
            {
                HotspotX = Mathf.RoundToInt(hotspot.x * ratio),
                HotspotY = Mathf.RoundToInt(hotspot.y * ratio),
                Mask = CreateBitmap(size, size, 1, 1, new byte[(size + 15) / 16 * 2 * size]),
                Color = CreateBitmap(size, size, 1, 32, Resize(image, size)),
            };
            IntPtr cursor = CreateIconIndirect(ref info);
            DeleteObject(info.Mask);
            DeleteObject(info.Color);
            return cursor;
        }

        /// <summary>
        /// 정사각형 이미지를 원하는 크기로 바꿔 비트맵 순서(위 줄부터, 파랑·초록·빨강·투명도)로 돌려줌
        /// </summary>
        private static byte[] Resize(Texture2D image, int size)
        {
            var pixels = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 투명한 픽셀의 색이 테두리에 섞이지 않도록 투명도를 곱해 평균을 냄
                    Vector3 sum = Vector3.zero;
                    float alpha = 0;
                    for (int n = 0; n < SampleCount * SampleCount; n++)
                    {
                        float u = (x + (n % SampleCount + .5f) / SampleCount) / size;
                        float v = 1 - (y + (n / SampleCount + .5f) / SampleCount) / size;
                        Color color = image.GetPixelBilinear(u, v);
                        sum += new Vector3(color.r, color.g, color.b) * color.a;
                        alpha += color.a;
                    }

                    if (alpha <= 0) continue;

                    int i = (y * size + x) * 4;
                    pixels[i] = ToByte(sum.z / alpha);
                    pixels[i + 1] = ToByte(sum.y / alpha);
                    pixels[i + 2] = ToByte(sum.x / alpha);
                    pixels[i + 3] = ToByte(alpha / (SampleCount * SampleCount));
                }
            }

            return pixels;
        }

        private static byte ToByte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255);
    }
}
#endif
