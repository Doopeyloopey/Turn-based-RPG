using OOP_final_project.Core;
using Spectre.Console;

namespace OOP_final_project.UI
{
    // Save slot table
    internal class SlotMenu
    {
        private static readonly string[] Headers = { "Slot", "Hero", "Class", "Lv", "Stage", "Gold", "Saved" };
        private static readonly bool[] Align = { false, false, false, true, true, true, false };

        private static List<string[]> BuildRows(int currentSlot, bool includeCancel)
        {
            int newest = FileManager.GetLastSavedSlot();

            List<string[]> rows = new List<string[]>();
            for (int i = 1; i <= 5; i++)
            {
                SlotInfo info = FileManager.GetSlotInfo(i);
                string slotCell = $"[yellow]{i}[/]";
                if (i == currentSlot) slotCell = $"[yellow]{i}[/] [cyan]*[/]";

                string savedCell = $"[grey]{Markup.Escape(info.Saved)}[/]";
                if (i == newest) savedCell = $"{Markup.Escape(info.Saved)} [yellow]★[/]";

                if (!info.Exists)
                    rows.Add(new string[] { slotCell, "[grey]No saved data[/]", "", "", "", "", "" });
                else if (info.Corrupted)
                    rows.Add(new string[] { slotCell, "[yellow]Corrupted slot[/]", "", "", "", "", savedCell });
                else
                    rows.Add(new string[] {
                        slotCell,
                        $"[blue]{Markup.Escape(info.Name)}[/]",
                        Markup.Escape(info.ClassName),
                        Markup.Escape(info.Level),
                        Markup.Escape(info.Stage),
                        $"[yellow]{Markup.Escape(info.Gold)}g[/]",
                        savedCell
                    });
            }
            if (includeCancel) rows.Add(new string[] { "[grey]6[/]", "Cancel", "", "", "", "", "" });
            return rows;
        }

        private static string BuildLegend(int currentSlot)
        {
            string legend = "";
            if (currentSlot > 0) legend = "* = current auto-save slot";

            if (FileManager.GetLastSavedSlot() > 0)
            {
                if (legend != "") legend += "   ";
                legend += "★ = newest save";
            }

            if (legend == "") return null;
            return $"[grey]{legend}[/]";
        }

        public static int Pick(string title)
        {
            return Pick(title, 0);
        }

        public static int Pick(string title, int currentSlot)
        {
            List<string[]> rows = BuildRows(currentSlot, true);

            int start = 0;
            if (currentSlot >= 1 && currentSlot <= 5) start = currentSlot - 1;

            int index = MenuUI.ShowTable(title, Headers, rows, Align, null, BuildLegend(currentSlot), start, rows.Count - 1);

            if (index >= 5) return 0;
            return index + 1;
        }

        public static void Print(string title)
        {
            Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.Title = new TableTitle($"[yellow]{title}[/]");
            for (int c = 0; c < Headers.Length; c++)
            {
                TableColumn col = new TableColumn($"[white]{Headers[c]}[/]");
                if (Align[c]) col.Alignment = Justify.Right;
                table.AddColumn(col);
            }
            foreach (string[] row in BuildRows(0, false)) table.AddRow(row);
            AnsiConsole.Write(table);

            string legend = BuildLegend(0);
            if (legend != null) AnsiConsole.MarkupLine(legend);
        }
    }
}
