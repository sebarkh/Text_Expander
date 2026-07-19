using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Text_Expander
{
    internal static class TextSender
    {
        private const uint InputKeyboard = 1;

        private const uint KeyEventFKeyUp = 0x0002;
        private const uint KeyEventFUnicode = 0x0004;

        private const int VkShift = 0x10;
        private const int VkControl = 0x11;
        private const int VkMenu = 0x12;
        private const int VkLeftWindows = 0x5B;
        private const int VkRightWindows = 0x5C;

        public static async Task SendAsync(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;

            await WaitForModifierKeysToBeReleasedAsync();

            foreach (char character in text)
            {
                SendCharacter(character);

                // Krótka przerwa zwiększa zgodność
                // z wolniejszymi aplikacjami.
                await Task.Delay(1);
            }
        }

        private static void SendCharacter(char character)
        {
            Input[] inputs =
            {
                CreateUnicodeInput(
                    character,
                    keyUp: false),

                CreateUnicodeInput(
                    character,
                    keyUp: true)
            };

            uint sentInputs = SendInput(
                (uint)inputs.Length,
                inputs,
                Marshal.SizeOf<Input>());

            if (sentInputs != inputs.Length)
            {
                int errorCode =
                    Marshal.GetLastWin32Error();

                throw new InvalidOperationException(
                    "Nie udało się wpisać znaku " +
                    $"„{character}”. Kod błędu Windows: {errorCode}");
            }
        }

        private static async Task WaitForModifierKeysToBeReleasedAsync()
        {
            const int maximumAttempts = 300;

            for (int attempt = 0;
                 attempt < maximumAttempts;
                 attempt++)
            {
                bool modifierIsPressed =
                    IsKeyPressed(VkShift) ||
                    IsKeyPressed(VkControl) ||
                    IsKeyPressed(VkMenu) ||
                    IsKeyPressed(VkLeftWindows) ||
                    IsKeyPressed(VkRightWindows);

                if (!modifierIsPressed)
                {
                    await Task.Delay(50);
                    return;
                }

                await Task.Delay(10);
            }

            throw new InvalidOperationException(
                "Nie zwolniono klawisza modyfikującego. " +
                "Puść Alt, Ctrl, Shift lub Windows i spróbuj ponownie.");
        }

        private static bool IsKeyPressed(
            int virtualKeyCode)
        {
            return (GetAsyncKeyState(
                        virtualKeyCode) &
                    0x8000) != 0;
        }

        private static Input CreateUnicodeInput(
            char character,
            bool keyUp)
        {
            return new Input
            {
                Type = InputKeyboard,
                Data = new InputUnion
                {
                    Keyboard = new KeyboardInput
                    {
                        VirtualKey = 0,
                        ScanCode = character,
                        Flags =
                            KeyEventFUnicode |
                            (keyUp
                                ? KeyEventFKeyUp
                                : 0),
                        Time = 0,
                        ExtraInfo = UIntPtr.Zero
                    }
                }
            };
        }

        [DllImport(
            "user32.dll",
            SetLastError = true)]
        private static extern uint SendInput(
            uint numberOfInputs,
            [In] Input[] inputs,
            int sizeOfInputStructure);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(
            int virtualKeyCode);

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint Type;
            public InputUnion Data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)]
            public MouseInput Mouse;

            [FieldOffset(0)]
            public KeyboardInput Keyboard;

            [FieldOffset(0)]
            public HardwareInput Hardware;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public ushort VirtualKey;
            public ushort ScanCode;
            public uint Flags;
            public uint Time;
            public UIntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int X;
            public int Y;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public UIntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HardwareInput
        {
            public uint Message;
            public ushort ParameterLow;
            public ushort ParameterHigh;
        }
    }
}