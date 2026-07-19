using System;
using System.Collections.Generic;
using System.Linq;

namespace Text_Expander
{
    internal sealed class ShortcutManager : IDisposable
    {
        private readonly KeyboardHook _keyboardHook;

        private IReadOnlyList<ShortcutDefinition> _shortcuts =
            Array.Empty<ShortcutDefinition>();

        private bool _disposed;

        public event Action<ShortcutDefinition>? ShortcutPressed;

        public ShortcutManager()
        {
            _keyboardHook = new KeyboardHook();
            _keyboardHook.KeyPressed += OnKeyPressed;
        }

        public void SetShortcuts(
            IReadOnlyList<ShortcutDefinition> shortcuts)
        {
            ObjectDisposedException.ThrowIf(
                _disposed,
                this);

            _shortcuts =
                shortcuts?.ToArray()
                ?? Array.Empty<ShortcutDefinition>();
        }

        private bool OnKeyPressed(
            KeyboardHookEventArgs eventArguments)
        {
            if (_disposed)
                return false;

            ShortcutDefinition? matchingShortcut =
                _shortcuts.FirstOrDefault(
                    shortcut =>
                        IsMatch(
                            shortcut,
                            eventArguments));

            if (matchingShortcut is null)
                return false;

            ShortcutPressed?.Invoke(
                matchingShortcut);

            // Blokujemy klawisz główny skrótu,
            // aby nie trafił do aktywnego programu.
            return true;
        }

        private static bool IsMatch(
            ShortcutDefinition shortcut,
            KeyboardHookEventArgs eventArguments)
        {
            if (shortcut.Key != eventArguments.Key)
                return false;

            /*
             * Windows realizuje AltGr jako:
             *
             *     lewy Ctrl + prawy Alt
             *
             * Dlatego podczas używania prawego Alta ignorujemy
             * automatycznie dodany lewy Ctrl, o ile skrót nie
             * wymaga go jawnie.
             */
            bool effectiveLeftControl =
                eventArguments.LeftControl &&
                !eventArguments.RightAlt;

            return
                shortcut.LeftAlt ==
                    eventArguments.LeftAlt &&

                shortcut.RightAlt ==
                    eventArguments.RightAlt &&

                shortcut.LeftControl ==
                    effectiveLeftControl &&

                shortcut.RightControl ==
                    eventArguments.RightControl &&

                shortcut.LeftShift ==
                    eventArguments.LeftShift &&

                shortcut.RightShift ==
                    eventArguments.RightShift &&

                shortcut.LeftWindows ==
                    eventArguments.LeftWindows &&

                shortcut.RightWindows ==
                    eventArguments.RightWindows;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            _keyboardHook.KeyPressed -=
                OnKeyPressed;

            _keyboardHook.Dispose();

            ShortcutPressed = null;

            _shortcuts =
                Array.Empty<ShortcutDefinition>();
        }
    }
}