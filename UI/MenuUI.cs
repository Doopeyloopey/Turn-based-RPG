using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.UI
{
    // Table menus and screen displays
    internal class MenuUI
    {
        public static int ShowTable(
            string title,
            string[] headers,
            List<string[]> rows,
            bool[] rightAligned,
            Action drawHeader,
            string footer,
            int startIndex,
            int escapeIndex,
            bool plain = true)
        {
            if (rows == null || rows.Count == 0) return -1;

            int index = Math.Max(0, Math.Min(startIndex, rows.Count - 1));
            int result = -1;

            AnsiConsole.Clear();
            if (drawHeader != null) drawHeader();

            AnsiConsole.Live(BuildView(title, headers, rows, rightAligned, footer, escapeIndex, index, plain))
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
                                if (index == 0) index = rows.Count - 1;
                                else index = index - 1;
                            }
                            else if (key.Key == ConsoleKey.DownArrow)
                            {
                                if (index == rows.Count - 1) index = 0;
                                else index = index + 1;
                            }
                            else if (key.Key >= ConsoleKey.D1 && key.Key < ConsoleKey.D1 + Math.Min(rows.Count, 9))
                            {
                                index = key.Key - ConsoleKey.D1;
                            }
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                result = index;
                                if (index != before) ctx.UpdateTarget(BuildView(title, headers, rows, rightAligned, footer, escapeIndex, index, plain));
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
                            ctx.UpdateTarget(BuildView(title, headers, rows, rightAligned, footer, escapeIndex, index, plain));
                            ctx.Refresh();
                        }
                    }
                });

            return result;
        }

        private static IRenderable BuildView(
            string title,
            string[] headers,
            List<string[]> rows,
            bool[] rightAligned,
            string footer,
            int escapeIndex,
            int index,
            bool plain)
        {
            if (plain) return BuildPlainView(title, headers, rows, rightAligned, footer, escapeIndex, index);

            Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.Title = new TableTitle($"[yellow]{title}[/]");

            table.AddColumn(new TableColumn(" "));
            for (int c = 0; c < headers.Length; c++)
            {
                string head = " ";
                if (headers[c].Length > 0) head = $"[white]{headers[c]}[/]";
                TableColumn col = new TableColumn(head);
                if (rightAligned != null && c < rightAligned.Length && rightAligned[c]) col.Alignment = Justify.Right;
                table.AddColumn(col);
            }

            for (int r = 0; r < rows.Count; r++)
            {
                string[] cells = new string[headers.Length + 1];
                if (r == index) cells[0] = "[yellow]►[/]";
                else cells[0] = " ";
                for (int c = 0; c < headers.Length; c++)
                {
                    string cell = "";
                    if (c < rows[r].Length && rows[r][c] != null) cell = rows[r][c];
                    if (r == index && cell.Length > 0) cell = $"[bold]{cell}[/]";
                    cells[c + 1] = cell;
                }
                table.AddRow(cells);
            }

            List<IRenderable> parts = new List<IRenderable> { table };
            if (footer != null) parts.Add(new Markup(footer));
            string jumpText = "";
            if (rows.Count > 1) jumpText = "   1-" + Math.Min(rows.Count, 9) + ": jump";
            string escapeText = "";
            if (escapeIndex >= 0) escapeText = "   Esc: back";
            parts.Add(new Markup("[grey]Up/Down: move" + jumpText + "   Enter: select" + escapeText + "[/]"));
            return new Rows(parts);
        }

        private static IRenderable BuildPlainView(
            string title,
            string[] headers,
            List<string[]> rows,
            bool[] rightAligned,
            string footer,
            int escapeIndex,
            int index)
        {
            const string gap = "   ";
            int columns = headers.Length;

            int[] width = new int[columns];
            for (int c = 0; c < columns; c++)
            {
                width[c] = Markup.Remove(headers[c]).Length;
                foreach (string[] row in rows)
                {
                    if (c < row.Length && row[c] != null) width[c] = Math.Max(width[c], Markup.Remove(row[c]).Length);
                }
            }

            int total = 2;
            for (int c = 0; c < columns; c++)
            {
                total += width[c];
                if (c > 0) total += gap.Length;
            }

            List<string> lines = new List<string>();

            int titleLength = Markup.Remove(title).Length;
            lines.Add(new string(' ', Math.Max(0, (total - titleLength) / 2)) + $"[yellow]{title}[/]");

            string[] headCells = new string[columns];
            for (int c = 0; c < columns; c++) headCells[c] = $"[white]{headers[c]}[/]";
            lines.Add("  " + JoinCells(headCells, width, rightAligned, gap));

            for (int r = 0; r < rows.Count; r++)
            {
                string[] cells = new string[columns];
                for (int c = 0; c < columns; c++)
                {
                    cells[c] = "";
                    if (c < rows[r].Length && rows[r][c] != null) cells[c] = rows[r][c];
                }

                if (r == index)
                {
                    string[] plainCells = new string[columns];
                    for (int c = 0; c < columns; c++) plainCells[c] = Markup.Escape(Markup.Remove(cells[c]));
                    lines.Add("[bold black on gold1]► " + JoinCells(plainCells, width, rightAligned, gap) + "[/]");
                }
                else lines.Add("  " + JoinCells(cells, width, rightAligned, gap));
            }

            Panel box = new Panel(new Markup(string.Join("\n", lines)))
            {
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Expand = false
            };

            List<IRenderable> parts = new List<IRenderable> { box };
            if (footer != null) parts.Add(new Markup(footer));
            string jumpText = "";
            if (rows.Count > 1) jumpText = "   1-" + Math.Min(rows.Count, 9) + ": jump";
            string escapeText = "";
            if (escapeIndex >= 0) escapeText = "   Esc: back";
            parts.Add(new Markup("[grey]Up/Down: move" + jumpText + "   Enter: select" + escapeText + "[/]"));
            return new Rows(parts);
        }

        private static string JoinCells(string[] cells, int[] width, bool[] rightAligned, string gap)
        {
            List<string> padded = new List<string>();
            for (int c = 0; c < cells.Length; c++)
            {
                int pad = Math.Max(0, width[c] - Markup.Remove(cells[c]).Length);
                bool right = rightAligned != null && c < rightAligned.Length && rightAligned[c];
                if (right) padded.Add(new string(' ', pad) + cells[c]);
                else padded.Add(cells[c] + new string(' ', pad));
            }
            return string.Join(gap, padded);
        }
    }
}
