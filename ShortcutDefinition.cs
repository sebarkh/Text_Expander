using System.Windows.Forms;

namespace Text_Expander
{
    internal sealed class ShortcutDefinition
    {
        public int Id { get; init; }

        public Keys Key { get; init; }

        public bool LeftAlt { get; init; }

        public bool RightAlt { get; init; }

        public bool LeftControl { get; init; }

        public bool RightControl { get; init; }

        public bool LeftShift { get; init; }

        public bool RightShift { get; init; }

        public bool LeftWindows { get; init; }

        public bool RightWindows { get; init; }

        public string Source { get; init; } = string.Empty;

        public string Text { get; init; } = string.Empty;
    }
}