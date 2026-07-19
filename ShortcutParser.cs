using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Text_Expander
{
    internal static class ShortcutParser
    {
        public static ShortcutDefinition Parse(
            string shortcutText,
            string expansionText,
            int id)
        {
            if (string.IsNullOrWhiteSpace(shortcutText))
            {
                throw new ArgumentException(
                    "Skrót nie może być pusty.",
                    nameof(shortcutText));
            }

            string source = shortcutText.Trim();

            return IsLegacySyntax(source)
                ? ParseLegacySyntax(
                    source,
                    expansionText,
                    id)
                : ParseNamedSyntax(
                    source,
                    expansionText,
                    id);
        }

        private static ShortcutDefinition ParseLegacySyntax(
            string source,
            string expansionText,
            int id)
        {
            bool leftAlt = false;
            bool leftControl = false;
            bool leftShift = false;
            bool leftWindows = false;

            int position = 0;

            while (position < source.Length)
            {
                char symbol = source[position];

                switch (symbol)
                {
                    case '!':
                        leftAlt = true;
                        position++;
                        break;

                    case '^':
                        leftControl = true;
                        position++;
                        break;

                    case '+':
                        leftShift = true;
                        position++;
                        break;

                    case '#':
                        leftWindows = true;
                        position++;
                        break;

                    default:
                        goto ModifiersFinished;
                }
            }

        ModifiersFinished:

            string keyText =
                source[position..].Trim();

            Keys key =
                ParseKey(
                    keyText,
                    source);

            return new ShortcutDefinition
            {
                Id = id,
                Source = source,
                Key = key,

                LeftAlt = leftAlt,
                RightAlt = false,

                LeftControl = leftControl,
                RightControl = false,

                LeftShift = leftShift,
                RightShift = false,

                LeftWindows = leftWindows,
                RightWindows = false,

                Text = expansionText
            };
        }

        private static ShortcutDefinition ParseNamedSyntax(
            string source,
            string expansionText,
            int id)
        {
            string[] parts =
                source.Split(
                    '+',
                    StringSplitOptions.TrimEntries |
                    StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
            {
                throw new FormatException(
                    $"Nieprawidłowa definicja skrótu: {source}");
            }

            string keyText = parts[^1];

            Keys key =
                ParseKey(
                    keyText,
                    source);

            bool leftAlt = false;
            bool rightAlt = false;

            bool leftControl = false;
            bool rightControl = false;

            bool leftShift = false;
            bool rightShift = false;

            bool leftWindows = false;
            bool rightWindows = false;

            IEnumerable<string> modifierParts =
                parts.Take(parts.Length - 1);

            foreach (string modifier in modifierParts)
            {
                switch (modifier.ToUpperInvariant())
                {
                    case "ALT":
                    case "LALT":
                    case "LEFTALT":
                        leftAlt = true;
                        break;

                    case "RALT":
                    case "RIGHTALT":
                    case "ALTGR":
                        rightAlt = true;
                        break;

                    case "CTRL":
                    case "CONTROL":
                    case "LCTRL":
                    case "LCONTROL":
                    case "LEFTCTRL":
                    case "LEFTCONTROL":
                        leftControl = true;
                        break;

                    case "RCTRL":
                    case "RCONTROL":
                    case "RIGHTCTRL":
                    case "RIGHTCONTROL":
                        rightControl = true;
                        break;

                    case "SHIFT":
                    case "LSHIFT":
                    case "LEFTSHIFT":
                        leftShift = true;
                        break;

                    case "RSHIFT":
                    case "RIGHTSHIFT":
                        rightShift = true;
                        break;

                    case "WIN":
                    case "WINDOWS":
                    case "LWIN":
                    case "LWINDOWS":
                    case "LEFTWIN":
                    case "LEFTWINDOWS":
                        leftWindows = true;
                        break;

                    case "RWIN":
                    case "RWINDOWS":
                    case "RIGHTWIN":
                    case "RIGHTWINDOWS":
                        rightWindows = true;
                        break;

                    default:
                        throw new FormatException(
                            $"Nieznany modyfikator „{modifier}” " +
                            $"w definicji skrótu: {source}");
                }
            }

            ValidateModifierSides(
                leftAlt,
                rightAlt,
                "Alt",
                source);

            ValidateModifierSides(
                leftControl,
                rightControl,
                "Ctrl",
                source);

            ValidateModifierSides(
                leftShift,
                rightShift,
                "Shift",
                source);

            ValidateModifierSides(
                leftWindows,
                rightWindows,
                "Windows",
                source);

            return new ShortcutDefinition
            {
                Id = id,
                Source = source,
                Key = key,

                LeftAlt = leftAlt,
                RightAlt = rightAlt,

                LeftControl = leftControl,
                RightControl = rightControl,

                LeftShift = leftShift,
                RightShift = rightShift,

                LeftWindows = leftWindows,
                RightWindows = rightWindows,

                Text = expansionText
            };
        }

        private static Keys ParseKey(
            string keyText,
            string source)
        {
            if (string.IsNullOrWhiteSpace(keyText))
            {
                throw new FormatException(
                    $"Brak klawisza w definicji skrótu: {source}");
            }

            if (!Enum.TryParse(
                    keyText,
                    ignoreCase: true,
                    out Keys key))
            {
                throw new FormatException(
                    $"Nieznany klawisz „{keyText}” " +
                    $"w definicji skrótu: {source}");
            }

            if (IsModifierKey(key))
            {
                throw new FormatException(
                    $"Brak klawisza głównego w definicji skrótu: {source}");
            }

            return key;
        }

        private static void ValidateModifierSides(
            bool left,
            bool right,
            string modifierName,
            string source)
        {
            if (left && right)
            {
                throw new FormatException(
                    $"Nie można jednocześnie użyć lewego i prawego " +
                    $"{modifierName} w skrócie: {source}");
            }
        }

        private static bool IsLegacySyntax(
            string source)
        {
            char firstCharacter = source[0];

            return firstCharacter == '!' ||
                   firstCharacter == '^' ||
                   firstCharacter == '+' ||
                   firstCharacter == '#';
        }

        private static bool IsModifierKey(
            Keys key)
        {
            return key == Keys.Menu ||
                   key == Keys.LMenu ||
                   key == Keys.RMenu ||
                   key == Keys.ControlKey ||
                   key == Keys.LControlKey ||
                   key == Keys.RControlKey ||
                   key == Keys.ShiftKey ||
                   key == Keys.LShiftKey ||
                   key == Keys.RShiftKey ||
                   key == Keys.LWin ||
                   key == Keys.RWin;
        }
    }
}