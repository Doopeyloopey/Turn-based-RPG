using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.Core
{
    // Two-panel menu: options and information
    internal class SplitMenu
    {
        private const int MenuWidth = 30;
        private const int InfoWidth = 50;
        private const int BodyLines = 8;

        public static int Show(
            string menuTitle,
            string[] labels,
            string infoTitle,
            Func<int, string> infoFor,
            Action drawHeader,
            int startIndex,
            int escapeIndex)
        {
            int index = Math.Max(0, Math.Min(startIndex, labels.Length - 1));
            int result = index;

            AnsiConsole.Clear();
            if (drawHeader != null) drawHeader();

            AnsiConsole.Live(Build(menuTitle, labels, infoTitle, InfoText(infoFor, index), index, escapeIndex))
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
                            else if (key.Key >= ConsoleKey.D1 && key.Key < ConsoleKey.D1 + labels.Length)
                                index = key.Key - ConsoleKey.D1;
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                result = index;
                                return;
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
                            ctx.UpdateTarget(Build(menuTitle, labels, infoTitle, InfoText(infoFor, index), index, escapeIndex));
                            ctx.Refresh();
                        }
                    }
                });

            return result;
        }

        private static string InfoText(Func<int, string> infoFor, int index)
        {
            if (infoFor == null) return "";
            return infoFor(index);
        }

        private static IRenderable BuildSingle(string menuTitle, string[] labels, int index, int escapeIndex)
        {
            int width = MenuWidth + InfoWidth + 1;
            int inner = width - 4;

            List<string> lines = new List<string>();
            for (int i = 0; i < labels.Length; i++)
            {
                string marker = "   ";
                if (i == index) marker = " ► ";

                string text = Markup.Escape((marker + (i + 1) + "  " + labels[i]).PadRight(inner));
                if (i == index) lines.Add($"[bold black on gold1]{text}[/]");
                else lines.Add($"[white]{text}[/]");

                if (i < labels.Length - 1) lines.Add("");
            }

            Panel panel = new Panel(new Markup(string.Join("\n", lines)))
            {
                Header = new PanelHeader($"[bold yellow]{menuTitle}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 1, 1, 1),
                Width = width
            };

            string escapeText = "";
            if (escapeIndex >= 0) escapeText = "   Esc: back";
            string hint = "\n[grey]Up/Down: move   1-" + labels.Length + ": jump   Enter: select" + escapeText + "[/]";

            return new Rows(
                Align.Center(panel),
                Align.Center(new Markup(hint))
            );
        }

        private static IRenderable Build(string menuTitle, string[] labels, string infoTitle, string infoText, int index, int escapeIndex)
        {
            if (infoTitle == null) return BuildSingle(menuTitle, labels, index, escapeIndex);

            int body = Math.Max(BodyLines, labels.Length);

            int inner = MenuWidth - 4;
            List<string> menuLines = new List<string>();
            for (int i = 0; i < labels.Length; i++)
            {
                string marker = "   ";
                if (i == index) marker = " ► ";

                string text = marker + (i + 1) + "  " + labels[i];
                text = Markup.Escape(text.PadRight(inner));

                if (i == index) menuLines.Add($"[bold black on gold1]{text}[/]");
                else menuLines.Add($"[white]{text}[/]");
            }
            while (menuLines.Count < body) menuLines.Add("");

            Panel menuPanel = new Panel(new Markup(string.Join("\n", menuLines)))
            {
                Header = new PanelHeader($"[bold yellow]{menuTitle}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = MenuWidth
            };

            List<string> infoLines = new List<string>(infoText.Split('\n'));
            while (infoLines.Count < body) infoLines.Add("");

            Panel infoPanel = new Panel(new Markup(string.Join("\n", infoLines)))
            {
                Header = new PanelHeader($"[bold yellow]{infoTitle}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = InfoWidth
            };

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn { NoWrap = true, Width = MenuWidth });
            grid.AddColumn(new GridColumn { NoWrap = true, Width = InfoWidth, Padding = new Padding(1, 0, 0, 0) });
            grid.AddRow(menuPanel, infoPanel);

            string escapeText = "";
            if (escapeIndex >= 0) escapeText = "   Esc: back";
            string hint = "\n[grey]Up/Down: move   1-" + labels.Length + ": jump   Enter: select" + escapeText + "[/]";

            return new Rows(
                Align.Center(grid),
                Align.Center(new Markup(hint))
            );
        }
    }
}
