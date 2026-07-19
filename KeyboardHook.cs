using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Text_Expander
{
    internal sealed class KeyboardHook : IDisposable
    {
        private const uint LeftShiftScanCode = 0x2A;
        private const uint RightShiftScanCode = 0x36;

        private readonly NativeMethods.LowLevelKeyboardProc _callback;

        private IntPtr _hookHandle;
        private bool _disposed;

        private bool _leftAltPressed;
        private bool _rightAltPressed;

        private bool _leftControlPressed;
        private bool _rightControlPressed;

        private bool _leftShiftPressed;
        private bool _rightShiftPressed;

        private bool _leftWindowsPressed;
        private bool _rightWindowsPressed;

        public event Func<KeyboardHookEventArgs, bool>? KeyPressed;

        public KeyboardHook()
        {
            _callback = HookCallback;
            _hookHandle = InstallHook();
        }

        private IntPtr InstallHook()
        {
            using Process currentProcess =
                Process.GetCurrentProcess();

            ProcessModule? currentModule =
                currentProcess.MainModule;

            string? moduleName =
                currentModule?.ModuleName;

            IntPtr moduleHandle =
                NativeMethods.GetModuleHandle(moduleName);

            IntPtr hookHandle =
                NativeMethods.SetWindowsHookEx(
                    NativeMethods.WhKeyboardLl,
                    _callback,
                    moduleHandle,
                    0);

            if (hookHandle == IntPtr.Zero)
            {
                int errorCode =
                    Marshal.GetLastWin32Error();

                throw new Win32Exception(
                    errorCode,
                    "Nie udało się zainstalować globalnego hooka klawiatury.");
            }

            return hookHandle;
        }

        private IntPtr HookCallback(
            int code,
            IntPtr wParam,
            IntPtr lParam)
        {
            if (code < 0 || _disposed)
            {
                return CallNext(
                    code,
                    wParam,
                    lParam);
            }

            int message =
                unchecked((int)(long)wParam);

            bool isKeyDown =
                message == NativeMethods.WmKeyDown ||
                message == NativeMethods.WmSysKeyDown;

            bool isKeyUp =
                message == NativeMethods.WmKeyUp ||
                message == NativeMethods.WmSysKeyUp;

            if (!isKeyDown && !isKeyUp)
            {
                return CallNext(
                    code,
                    wParam,
                    lParam);
            }

            NativeMethods.KbdLlHookStruct keyboardData =
                Marshal.PtrToStructure<
                    NativeMethods.KbdLlHookStruct>(lParam);

            bool isInjected =
                (keyboardData.Flags &
                    NativeMethods.LlkhfInjected) != 0 ||
                (keyboardData.Flags &
                    NativeMethods.LlkhfLowerIlInjected) != 0;

            if (isInjected)
            {
                return CallNext(
                    code,
                    wParam,
                    lParam);
            }

            Keys key =
                (Keys)keyboardData.VirtualKeyCode;

            Keys resolvedKey =
                ResolveModifierKey(
                    key,
                    keyboardData);

            if (IsModifierKey(resolvedKey))
            {
                UpdateModifierState(
                    resolvedKey,
                    isKeyDown);

                return CallNext(
                    code,
                    wParam,
                    lParam);
            }

            if (!isKeyDown)
            {
                return CallNext(
                    code,
                    wParam,
                    lParam);
            }

            var eventArguments =
                new KeyboardHookEventArgs(
                    key,
                    _leftAltPressed,
                    _rightAltPressed,
                    _leftControlPressed,
                    _rightControlPressed,
                    _leftShiftPressed,
                    _rightShiftPressed,
                    _leftWindowsPressed,
                    _rightWindowsPressed);

            bool suppressKey =
                RaiseKeyPressed(eventArguments);

            if (suppressKey)
                return new IntPtr(1);

            return CallNext(
                code,
                wParam,
                lParam);
        }

        private static Keys ResolveModifierKey(
            Keys key,
            NativeMethods.KbdLlHookStruct keyboardData)
        {
            bool isExtended =
                (keyboardData.Flags &
                    NativeMethods.LlkhfExtended) != 0;

            return key switch
            {
                Keys.Menu =>
                    isExtended
                        ? Keys.RMenu
                        : Keys.LMenu,

                Keys.ControlKey =>
                    isExtended
                        ? Keys.RControlKey
                        : Keys.LControlKey,

                Keys.ShiftKey =>
                    keyboardData.ScanCode == RightShiftScanCode
                        ? Keys.RShiftKey
                        : Keys.LShiftKey,

                _ => key
            };
        }

        private void UpdateModifierState(
            Keys key,
            bool pressed)
        {
            switch (key)
            {
                case Keys.LMenu:
                    _leftAltPressed = pressed;
                    break;

                case Keys.RMenu:
                    _rightAltPressed = pressed;
                    break;

                case Keys.LControlKey:
                    _leftControlPressed = pressed;
                    break;

                case Keys.RControlKey:
                    _rightControlPressed = pressed;
                    break;

                case Keys.LShiftKey:
                    _leftShiftPressed = pressed;
                    break;

                case Keys.RShiftKey:
                    _rightShiftPressed = pressed;
                    break;

                case Keys.LWin:
                    _leftWindowsPressed = pressed;
                    break;

                case Keys.RWin:
                    _rightWindowsPressed = pressed;
                    break;
            }
        }

        private static bool IsModifierKey(
            Keys key)
        {
            return key == Keys.LMenu ||
                   key == Keys.RMenu ||
                   key == Keys.LControlKey ||
                   key == Keys.RControlKey ||
                   key == Keys.LShiftKey ||
                   key == Keys.RShiftKey ||
                   key == Keys.LWin ||
                   key == Keys.RWin;
        }

        private bool RaiseKeyPressed(
            KeyboardHookEventArgs eventArguments)
        {
            Func<KeyboardHookEventArgs, bool>? handlers =
                KeyPressed;

            if (handlers is null)
                return false;

            foreach (Delegate handler
                     in handlers.GetInvocationList())
            {
                try
                {
                    var typedHandler =
                        (Func<KeyboardHookEventArgs, bool>)handler;

                    if (typedHandler(eventArguments))
                        return true;
                }
                catch
                {
                    // Błąd jednego odbiorcy nie może zatrzymać hooka.
                }
            }

            return false;
        }

        private IntPtr CallNext(
            int code,
            IntPtr wParam,
            IntPtr lParam)
        {
            return NativeMethods.CallNextHookEx(
                _hookHandle,
                code,
                wParam,
                lParam);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_hookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(
                    _hookHandle);

                _hookHandle = IntPtr.Zero;
            }

            KeyPressed = null;
        }
    }

    internal sealed class KeyboardHookEventArgs
    {
        public KeyboardHookEventArgs(
            Keys key,
            bool leftAlt,
            bool rightAlt,
            bool leftControl,
            bool rightControl,
            bool leftShift,
            bool rightShift,
            bool leftWindows,
            bool rightWindows)
        {
            Key = key;

            LeftAlt = leftAlt;
            RightAlt = rightAlt;

            LeftControl = leftControl;
            RightControl = rightControl;

            LeftShift = leftShift;
            RightShift = rightShift;

            LeftWindows = leftWindows;
            RightWindows = rightWindows;
        }

        public Keys Key { get; }

        public bool LeftAlt { get; }

        public bool RightAlt { get; }

        public bool LeftControl { get; }

        public bool RightControl { get; }

        public bool LeftShift { get; }

        public bool RightShift { get; }

        public bool LeftWindows { get; }

        public bool RightWindows { get; }
    }
}