using System;
using System.Collections.Generic;
using System.IO;

namespace Text_Expander
{
    internal sealed class ConfigLoader
    {
        public IReadOnlyList<ShortcutDefinition> Load(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException(
                    "Ścieżka pliku konfiguracji nie może być pusta.",
                    nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "Nie znaleziono pliku konfiguracji.",
                    filePath);
            }

            string[] lines = File.ReadAllLines(filePath);

            var shortcuts = new List<ShortcutDefinition>();
            int shortcutId = 1;

            for (int lineNumber = 0;
                 lineNumber < lines.Length;
                 lineNumber++)
            {
                string line = lines[lineNumber].Trim();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("# ", StringComparison.Ordinal) ||
                    line.StartsWith("//", StringComparison.Ordinal) ||
                    line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                int separatorPosition = FindSeparatorPosition(line);

                if (separatorPosition < 0)
                {
                    throw new FormatException(
                        $"Błędny wpis w linii {lineNumber + 1}: {line}");
                }

                string shortcutText =
                    line[..separatorPosition].Trim();

                string expansionText =
                    line[(separatorPosition + 1)..].TrimStart();

                ShortcutDefinition shortcut =
                    ShortcutParser.Parse(
                        shortcutText,
                        expansionText,
                        shortcutId);

                shortcuts.Add(shortcut);
                shortcutId++;
            }

            return shortcuts;
        }

        private static int FindSeparatorPosition(string line)
        {
            for (int position = 0;
                 position < line.Length;
                 position++)
            {
                if (char.IsWhiteSpace(line[position]))
                    return position;
            }

            return -1;
        }
    }
}