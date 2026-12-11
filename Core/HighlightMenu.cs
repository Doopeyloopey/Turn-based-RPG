using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.Core
{
    // One-panel menu with a highlighted row
    internal class HighlightMenu
    {
        public const int PanelWidth = 78;

        public static int Show(
            string title,
            string[] labels,
            string[] tags,
            Action drawHeader,
            int startIndex,
            int escapeIndex,
            string[] tagColors = null,
            bool[] disabled = null,
            string subtitle = null,
            string titleColor = "yellow",
            string borderColor = "aqua",
            bool center = false)
        {
            int index = Math.Max(0, Math.Min(startIndex, labels.Length - 1));
            int result = index;

            AnsiConsole.Clear();
            if (drawHeader != null) drawHeader();

            AnsiConsole.Live(Build(title, labels, tags, tagColors, disabled, subtitle, titleColor, borderColor, index, escapeIndex, center))
                .AutoClear(false)
                .Start(ctx =>
                {
                    ctx.Refresh();

                    while (true)
                    {
                        int before = index;

                        do
                        {
                            ConsoleKeyInfo key = Console.ReadKey(true);

                            if (key.Key == ConsoleKey.UpArrow)
                            {
                                if (index == 0) index = labels.Length - 1;
                                else index = index - 1;
                            }
                            else if (key.Key == ConsoleKey.DownArrow)
                            {
                                if (index == labels.Length - 1) index = 0;
                                else index = index + 1;
                            }
                            else if (key.Key >= ConsoleKey.D1 && key.Key < ConsoleKey.D1 + Math.Min(labels.Length, 9))
                            {
                                index = key.Key - ConsoleKey.D1;
                            }
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                if (!IsDisabled(disabled, index))
                                {
                                    result = index;
                                    return;
                                }
                            }
                            else if (key.Key == ConsoleKey.Escape && escapeIndex >= 0)
                            {
                                result = escapeIndex;
                                return;
                            }
                        }
                        while (Console.KeyAvailable);

                        if (index != before)
                        {
                            ctx.UpdateTarget(Build(title, labels, tags, tagColors, disabled, subtitle, titleColor, borderColor, index, escapeIndex, center));
                            ctx.Refresh();
                        }
                    }
                });

            return result;
        }

        private static bool IsDisabled(bool[] disabled, int i)
        {
            return disabled != null && i < disabled.Length && disabled[i];
        }

        private static IRenderable Build(
            string title,
            string[] labels,
            string[] tags,
            string[] tagColors,
            bool[] disabled,
            string subtitle,
            string titleColor,
            string borderColor,
            int index,
            int escapeIndex,
            bool center)
        {
            int inner = PanelWidth - 4;
            List<string> lines = new List<string>();

            if (subtitle != null) lines.Add($"[grey]{Markup.Escape(subtitle)}[/]");

            for (int i = 0; i < labels.Length; i++)
            {
                bool selected = (i == index);
                bool off = IsDisabled(disabled, i);

                string marker = "   ";
                if (selected) marker = " ► ";

                string left = marker + (i + 1) + "  " + labels[i];

                string tag = "";
                if (tags != null && i < tags.Length && tags[i] != null) tag = tags[i];

                int gap = inner - left.Length - tag.Length;
                if (gap < 1) gap = 1;

                string leftText = Markup.Escape(left) + new string(' ', gap);
                string tagText = Markup.Escape(tag);

                if (selected && off) lines.Add($"[bold black on grey]{leftText}{tagText}[/]");
                else if (selected) lines.Add($"[bold black on gold1]{leftText}{tagText}[/]");
                else if (off) lines.Add($"[grey]{leftText}{tagText}[/]");
                else
                {
                    string color = "grey";
                    if (tagColors != null && i < tagColors.Length && tagColors[i] != null) color = tagColors[i];

                    string tagPart = "";
                    if (tagText != "") tagPart = $"[{color}]{tagText}[/]";

                    lines.Add($"[white]{leftText}[/]{tagPart}");
                }
            }

            Panel panel = new Panel(new Markup(string.Join("\n", lines)))
            {
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse(borderColor),
                Padding = new Padding(1, 0, 1, 0),
                Width = PanelWidth
            };
            if (title != null) panel.Header = new PanelHeader($"[{titleColor}]{Markup.Escape(title)}[/]");

            string jumpText = "";
            if (labels.Length > 1) jumpText = "   1-" + Math.Min(labels.Length, 9) + ": jump";

            string escapeText = "";
            if (escapeIndex >= 0) escapeText = "   Esc: back";

            string hint = "\n[grey]Up/Down: move" + jumpText + "   Enter: select" + escapeText + "[/]";
            if (center) return new Rows(Align.Center(panel), Align.Center(new Markup(hint)));
            return new Rows(panel, new Markup(hint));
        }
    }
}
