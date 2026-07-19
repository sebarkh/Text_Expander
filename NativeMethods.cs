using System;
using System.Runtime.InteropServices;

namespace Text_Expander
{
    internal static class NativeMethods
    {
        internal const int WhKeyboardLl = 13;

        internal const int WmKeyDown = 0x0100;
        internal const int WmKeyUp = 0x0101;
        internal const int WmSysKeyDown = 0x0104;
        internal const int WmSysKeyUp = 0x0105;

        internal const int VkShift = 0x10;
        internal const int VkControl = 0x11;
        internal const int VkMenu = 0x12;

        internal const int VkLeftShift = 0xA0;
        internal const int VkRightShift = 0xA1;
        internal const int VkLeftControl = 0xA2;
        internal const int VkRightControl = 0xA3;
        internal const int VkLeftMenu = 0xA4;
        internal const int VkRightMenu = 0xA5;

        internal const int VkLeftWindows = 0x5B;
        internal const int VkRightWindows = 0x5C;

        internal const uint LlkhfExtended = 0x00000001;
        internal const uint LlkhfLowerIlInjected = 0x00000002;
        internal const uint LlkhfInjected = 0x00000010;
        internal const uint LlkhfAltDown = 0x00000020;
        internal const uint LlkhfUp = 0x00000080;

        internal delegate IntPtr LowLevelKeyboardProc(
            int code,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport(
            "user32.dll",
            SetLastError = true)]
        internal static extern IntPtr SetWindowsHookEx(
            int hookId,
            LowLevelKeyboardProc callback,
            IntPtr moduleHandle,
            uint threadId);

        [DllImport(
            "user32.dll",
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnhookWindowsHookEx(
            IntPtr hookHandle);

        [DllImport("user32.dll")]
        internal static extern IntPtr CallNextHookEx(
            IntPtr hookHandle,
            int code,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport(
            "kernel32.dll",
            CharSet = CharSet.Unicode,
            SetLastError = true)]
        internal static extern IntPtr GetModuleHandle(
            string? moduleName);

        [StructLayout(LayoutKind.Sequential)]
        internal struct KbdLlHookStruct
        {
            public uint VirtualKeyCode;
            public uint ScanCode;
            public uint Flags;
            public uint Time;
            public UIntPtr ExtraInfo;
        }
    }
}