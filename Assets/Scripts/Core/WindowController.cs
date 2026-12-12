using System;
using System.Collections;
using UnityEngine;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace JellyMine.Core
{
    public class WindowController : MonoBehaviour
    {
        public static WindowController Instance { get; private set; }

        [Header("투명 플로팅 창 설정")]
        [SerializeField] private int windowWidth = 420;
        [SerializeField] private int windowHeight = 420;
        [SerializeField] private int targetFrameRate = 30;
        [SerializeField] private bool startBorderless = true;
        [SerializeField] private bool startTransparent = true;
        [SerializeField] private bool startAlwaysOnTop = true;

        public bool IsAlwaysOnTop { get; private set; }
        public event Action<bool> OnAlwaysOnTopChanged;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;

        private const int WS_CAPTION = 0x00C00000;
        private const int WS_THICKFRAME = 0x00040000;
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_MAXIMIZEBOX = 0x00010000;
        private const int WS_SYSMENU = 0x00080000;
        private const int WS_POPUP = unchecked((int)0x80000000);

        private const int WS_EX_LAYERED = 0x00080000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;

        private const uint WM_NCLBUTTONDOWN = 0x00A1;
        private static readonly IntPtr HTCAPTION = new IntPtr(0x02);
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        private IntPtr _windowHandle = IntPtr.Zero;

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int x,
            int y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS margins);
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ApplyRuntimeDefaults();
            ConfigureTransparentCamera();
        }

        private void Start()
        {
            StartCoroutine(InitializeWindowNextFrame());
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ApplyRuntimeDefaults()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Screen.SetResolution(windowWidth, windowHeight, FullScreenMode.Windowed);
        }

        private void ConfigureTransparentCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindFirstObjectByType<Camera>();
            }

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }
        }

        private IEnumerator InitializeWindowNextFrame()
        {
            yield return null;

            ConfigureTransparentCamera();

            if (startBorderless)
            {
                ApplyBorderlessWindow();
            }

            if (startTransparent)
            {
                ApplyTransparentOverlay();
            }

            SetAlwaysOnTop(startAlwaysOnTop);
        }

        public void ApplyBorderlessWindow()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = ResolveWindowHandle();
            if (hwnd == IntPtr.Zero)
            {
                Debug.LogWarning("[창제어] 테두리 없는 창을 적용할 윈도우 핸들을 찾지 못했습니다.");
                return;
            }

            int style = GetWindowLong(hwnd, GWL_STYLE);
            style &= ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU);
            style |= WS_POPUP;

            SetWindowLong(hwnd, GWL_STYLE, style);
            SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                windowWidth,
                windowHeight,
                SWP_NOMOVE | SWP_NOZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
#else
            Debug.Log($"[창제어] 에디터 테스트 모드: 테두리 없는 {windowWidth}x{windowHeight} 창 시뮬레이션");
#endif
        }

        public void ApplyTransparentOverlay()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = ResolveWindowHandle();
            if (hwnd == IntPtr.Zero)
            {
                Debug.LogWarning("[창제어] 투명 배경 오버레이를 적용할 윈도우 핸들을 찾지 못했습니다.");
                return;
            }

            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            exStyle |= WS_EX_LAYERED;
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle);

            MARGINS margins = new MARGINS
            {
                cxLeftWidth = -1,
                cxRightWidth = -1,
                cyTopHeight = -1,
                cyBottomHeight = -1
            };

            DwmExtendFrameIntoClientArea(hwnd, ref margins);
            SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                windowWidth,
                windowHeight,
                SWP_NOMOVE | SWP_NOZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
#else
            Debug.Log("[창제어] 에디터 테스트 모드: 투명 배경 오버레이(DWM + WS_EX_LAYERED) 시뮬레이션");
#endif
        }

        public void ToggleAlwaysOnTop()
        {
            SetAlwaysOnTop(!IsAlwaysOnTop);
        }

        public void SetAlwaysOnTop(bool enabled)
        {
            IsAlwaysOnTop = enabled;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = ResolveWindowHandle();
            if (hwnd != IntPtr.Zero)
            {
                IntPtr insertAfter = enabled ? HWND_TOPMOST : HWND_NOTOPMOST;
                SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
            }
            else
            {
                Debug.LogWarning("[창제어] 항상 위 고정을 적용할 윈도우 핸들을 찾지 못했습니다.");
            }
#else
            Debug.Log($"[창제어] 에디터 테스트 모드: 항상 위 고정 = {(enabled ? "켜짐" : "꺼짐")}");
#endif

            OnAlwaysOnTopChanged?.Invoke(IsAlwaysOnTop);
        }

        public void BeginWindowDrag()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            IntPtr hwnd = ResolveWindowHandle();
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            ReleaseCapture();
            SendMessage(hwnd, WM_NCLBUTTONDOWN, HTCAPTION, IntPtr.Zero);
#else
            Debug.Log("[창제어] 에디터 테스트 모드: 미니멀 바 창 드래그 호출됨");
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private IntPtr ResolveWindowHandle()
        {
            if (_windowHandle != IntPtr.Zero)
            {
                return _windowHandle;
            }

            _windowHandle = GetActiveWindow();
            if (_windowHandle == IntPtr.Zero)
            {
                _windowHandle = GetForegroundWindow();
            }

            return _windowHandle;
        }
#endif
    }
}
