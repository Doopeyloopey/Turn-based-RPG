using Spectre.Console;

namespace OOP_final_project.Core
{
    // Shared console helper methods
    internal class UIHelper
    {
        public static void Pause()
        {
            Pause("Press any key to continue...");
        }

        public static void Pause(string message)
        {
            AnsiConsole.MarkupLine($"\n[bold green]{Markup.Escape(message)}[/]");
            Console.ReadKey(true);
        }

        public static string Bar(int current, int max)
        {
            return Bar(current, max, null);
        }

        public static string Bar(int current, int max, string fixedColor)
        {
            if (max <= 0) max = 1;
            current = Math.Max(0, Math.Min(current, max));
            const int width = 10;

            int pct = (int)Math.Round(100.0 * current / max);
            int filled = (int)Math.Round((double)current / max * width);
            if (current > 0 && filled == 0) filled = 1;

            string color;
            if (fixedColor != null) color = fixedColor;
            else if (pct > 50) color = "green";
            else if (pct > 25) color = "yellow";
            else color = "red";

            return $"[{color}]{new string('█', filled)}[/][grey]{new string('░', width - filled)}[/] {pct}%";
        }

        public static bool Confirm(string question, string yesText, string noText, bool dangerous)
        {
            return Confirm("CONFIRM", question, yesText, noText, dangerous);
        }

        public static bool Confirm(string title, string question, string yesText, string noText, bool dangerous)
        {
            string[] labels;
            int yesRow;
            int noRow;
            string color;

            if (dangerous)
            {
                labels = new string[] { noText, yesText };
                noRow = 0;
                yesRow = 1;
                color = "red";
            }
            else
            {
                labels = new string[] { yesText, noText };
                yesRow = 0;
                noRow = 1;
                color = "yellow";
            }

            Action drawHeader = () =>
            {
                AnsiConsole.WriteLine();

                var headerPanel = new Panel(new Markup($"[bold {color}]{Markup.Escape(title)}[/]").Centered())
                {
                    Border = BoxBorder.Rounded,
                    BorderStyle = new Style(Style.Parse(color).Foreground),
                    Padding = new Padding(4, 1),
                    Width = 60
                };

                AnsiConsole.Write(Align.Center(headerPanel));
                AnsiConsole.WriteLine();

                int space = Math.Max(0, (AnsiConsole.Profile.Height - 8) / 2 - 7);
                for (int i = 0; i < space; i++) AnsiConsole.WriteLine();
            };

            int pick = HighlightMenu.Show(
                null,
                labels,
                null,
                drawHeader,
                0,
                noRow,
                subtitle: question,
                titleColor: color,
                borderColor: color,
                center: true);

            return pick == yesRow;
        }
    }
}
