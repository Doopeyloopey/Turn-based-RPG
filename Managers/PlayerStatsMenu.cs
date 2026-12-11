using OOP_final_project.Core;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.Managers
{
    // Player statistics screen for the admin
    internal static class PlayerStatsMenu
    {
        private const int BarWidth = 60;

        public static void Run()
        {
            string[] labels = {
                "Win rate %",
                "Wins vs defeats",
                "Highest level",
                "Players per class",
                "Statistics by mode",
                "Back"
            };
            int index = 0;
            bool open = true;

            while (open)
            {
                List<PlayerStats> all = StatsManager.LoadAll();

                index = SplitMenu.Show(
                    "PLAYER STATISTICS",
                    labels,
                    "PREVIEW",
                    row => StatsInfo(row, all),
                    () => DrawStatsHeader(all.Count),
                    index,
                    labels.Length - 1);

                if (index == 5) { open = false; continue; }

                if (all.Count == 0)
                {
                    AnsiConsole.MarkupLine("\n[yellow]No player accounts have been registered yet.[/]");
                    UIHelper.Pause();
                    continue;
                }

                if (index == 0) ShowWinRate(all);
                else if (index == 1) ShowWinsVsDefeats(all);
                else if (index == 2) ShowHighestLevel(all);
                else if (index == 3) ShowPlayersPerClass(all);
                else if (index == 4) ShowStatistics();
            }
        }

        private static void DrawStatsHeader(int playerCount)
        {
            AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]PLAYER STATISTICS[/]"));
            AnsiConsole.MarkupLine($"[grey]{playerCount} player(s). Records belong to the player, so deleting a save slot never erases them.[/]\n");
        }

        private static string StatsInfo(int row, List<PlayerStats> all)
        {
            if (row == 5) return "[bold]Back[/]\n\n[grey]Return to the admin menu.[/]";
            if (all.Count == 0) return "[yellow]No player accounts have[/]\n[yellow]been registered yet.[/]";

            int battles = 0;
            foreach (PlayerStats s in all) battles += s.TotalBattles;

            string players = $"{all.Count} players";
            if (all.Count == 1) players = "1 player";
            string footer = $"[grey]{players} · {battles} battles in total[/]";

            if (row >= 0 && row <= 2)
            {
                List<PlayerStats> ranked = Ranked(all, row);

                string title = "Top players by win rate";
                if (row == 1) title = "Most battles fought";
                else if (row == 2) title = "Highest hero level";

                double max = 1;
                foreach (PlayerStats s in all) max = Math.Max(max, Metric(s, row));

                string text = $"[cyan]{title}[/]";
                int shown = Math.Min(3, ranked.Count);
                for (int i = 0; i < shown; i++)
                {
                    PlayerStats s = ranked[i];
                    string name = s.Player;
                    if (name.Length > 10) name = name.Substring(0, 10);
                    name = Markup.Escape(name.PadRight(10));

                    string detail;
                    if (row == 0)
                    {
                        string color = "red";
                        if (s.WinRate >= 60) color = "green";
                        else if (s.WinRate >= 40) color = "yellow";
                        detail = $"{MiniBar(s.WinRate, 100, color)} {s.WinRate:0}%";
                    }
                    else if (row == 1)
                    {
                        detail = $"[green]{s.Wins}[/] won / [red]{s.Defeats}[/] lost";
                    }
                    else
                    {
                        detail = $"{MiniBar(s.HighestLevel, max, "yellow")} Lv {s.HighestLevel}";
                    }

                    text += $"\n[yellow]{i + 1}[/] {name} {detail}";
                }
                return text + "\n\n" + footer;
            }

            if (row == 3)
            {
                int[] family = new int[3];
                int withoutHero = 0;
                foreach (PlayerStats s in all)
                {
                    int position = Array.IndexOf(StatsManager.ClassOrder, s.HeroClass);
                    if (position >= 0) family[position / 3]++;
                    else withoutHero++;
                }

                string text =
                    "[cyan]Players per class line[/]\n" +
                    $"[red]Warrior line[/]   {family[0]}\n" +
                    $"[blue]Mage line[/]      {family[1]}\n" +
                    $"[purple]Rogue line[/]     {family[2]}";
                if (withoutHero > 0) text += $"\n[grey]{withoutHero} without a hero yet[/]";
                return text + "\n\n" + footer;
            }

            if (row == 4)
                return "[bold]Top 5 charts, then the table[/]\n\nPage 1: top 5 for each stat.\nNext pages: table, 10 per page.\nKeys 1-3: Normal, Hard, Extreme.\n\n" + footer;

            return "[bold]Back[/]";
        }

        private static double Metric(PlayerStats s, int row)
        {
            if (row == 0) return s.WinRate;
            if (row == 1) return s.TotalBattles;
            return s.HighestLevel;
        }

        private static List<PlayerStats> Ranked(List<PlayerStats> all, int row)
        {
            List<PlayerStats> list = new List<PlayerStats>(all);
            list.Sort((a, b) => Metric(b, row).CompareTo(Metric(a, row)));
            return list;
        }

        private static string MiniBar(double value, double max, string color)
        {
            if (max <= 0) max = 1;
            int filled = (int)Math.Round(10 * value / max);
            if (filled < 0) filled = 0;
            if (filled > 10) filled = 10;

            string on = "";
            if (filled > 0) on = $"[{color}]{new string('█', filled)}[/]";

            string off = "";
            if (filled < 10) off = $"[grey]{new string('░', 10 - filled)}[/]";

            return on + off;
        }

        public static void ShowMyRecord(string player)
        {
            PlayerStats s = StatsManager.Load(player);

            BarChart battles = new BarChart
            {
                Width = BarWidth,
                Label = "[bold]Your battles[/]"
            };
            battles.AddItem("Won", s.Wins, Color.Green);
            battles.AddItem("Lost", s.Defeats, Color.Red);

            BarChart progress = new BarChart
            {
                Width = BarWidth,
                MaxValue = 100,
                Label = "[bold]Your progress[/]"
            };
            progress.AddItem("Highest stage (of 100)", s.HighestStage, Color.Aqua);
            progress.AddItem("Win rate (%)", Math.Round(s.WinRate, 1), Color.Yellow);

            AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]YOUR RECORD[/]"));
            AnsiConsole.WriteLine();
            AnsiConsole.Write(battles);
            AnsiConsole.WriteLine();
            ShowLastBattlesChart();
            AnsiConsole.Write(progress);
            AnsiConsole.WriteLine();
        }

        private const int LastBattlesShown = 10;
        private const int LastBattlesBarWidth = 30;

        private static void ShowLastBattlesChart()
        {
            List<string[]> rows = new List<string[]>();
            foreach (string line in FileManager.GetRecentBattles(LastBattlesShown * 3))
            {
                string[] parts = line.Split(new string[] { " | " }, StringSplitOptions.None);
                if (parts.Length < 4 || !parts[0].Contains("] Winner: ")) continue;

                string winner = parts[0].Substring(parts[0].IndexOf("] Winner: ") + "] Winner: ".Length);
                bool won = !(winner.EndsWith(")") && winner.Contains(" ("));

                string enemy = winner;
                int dealt = -1;
                int taken = -1;
                for (int i = 2; i < parts.Length; i++)
                {
                    if (parts[i].StartsWith("Defeated ") && won)
                    {
                        enemy = parts[i].Substring("Defeated ".Length);
                        int onStage = enemy.IndexOf(" on Stage ");
                        if (onStage >= 0) enemy = enemy.Substring(0, onStage);
                    }
                    else if (parts[i].StartsWith("Dealt "))
                    {
                        foreach (string piece in parts[i].Split(','))
                        {
                            string p = piece.Trim();
                            if (p.StartsWith("Dealt ")) int.TryParse(p.Substring(6), out dealt);
                            else if (p.StartsWith("Taken ")) int.TryParse(p.Substring(6), out taken);
                        }
                    }
                }
                if (dealt < 0 || taken < 0) continue;

                int bracket = enemy.IndexOf(" (");
                if (bracket > 0) enemy = enemy.Substring(0, bracket);
                rows.Add(new string[] { enemy, won ? "W" : "L", dealt.ToString(), taken.ToString() });
            }

            AnsiConsole.MarkupLine($"[bold]Your last {LastBattlesShown} battles: damage dealt vs taken[/]");
            if (rows.Count == 0)
            {
                AnsiConsole.MarkupLine("[grey]No battles with damage numbers yet. Fight a stage to fill this chart.[/]\n");
                return;
            }

            int first = Math.Max(0, rows.Count - LastBattlesShown);
            int biggest = 1;
            for (int i = first; i < rows.Count; i++)
                biggest = Math.Max(biggest, int.Parse(rows[i][2]) + int.Parse(rows[i][3]));

            AnsiConsole.MarkupLine("[green]█[/] dealt   [red]█[/] taken   [green]W[/] = won [red]L[/]= lost");
            for (int i = first; i < rows.Count; i++)
            {
                int dealt = int.Parse(rows[i][2]);
                int taken = int.Parse(rows[i][3]);

                int greenLen = (int)Math.Round((double)LastBattlesBarWidth * dealt / biggest);
                int redLen = (int)Math.Round((double)LastBattlesBarWidth * taken / biggest);
                if (greenLen + redLen > LastBattlesBarWidth) redLen = LastBattlesBarWidth - greenLen;
                int emptyLen = LastBattlesBarWidth - greenLen - redLen;

                string name = rows[i][0];
                if (name.Length > 18) name = name.Substring(0, 15) + "...";
                string label = $"#{i - first + 1} {name}".PadRight(22);
                string result = rows[i][1] == "W" ? "[green]W[/]" : "[red]L[/]";

                AnsiConsole.MarkupLine(
                    $"{Markup.Escape(label)} {result} " +
                    $"[green]{new string('█', greenLen)}[/][red]{new string('█', redLen)}[/][grey]{new string('░', emptyLen)}[/] " +
                    $"[green]{dealt}[/] / [red]{taken}[/]");
            }
            AnsiConsole.WriteLine();
        }

        private static void Header(string title)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Spectre.Console.Rule($"[bold cyan]{title}[/]"));
            AnsiConsole.WriteLine();
        }

        private static void Footer()
        {
            AnsiConsole.MarkupLine("\n[grey]Players with no battles yet show 0.[/]");
            UIHelper.Pause();
        }

        private static void ShowWinRate(List<PlayerStats> all)
        {
            Header("WIN RATE % PER PLAYER");

            BarChart chart = new BarChart
            {
                Width = BarWidth,
                MaxValue = 100,
                Label = "[bold]Win rate (%) = battles won / total battles[/]"
            };

            foreach (PlayerStats s in all)
            {
                Color color = s.WinRate >= 60 ? Color.Green : (s.WinRate >= 40 ? Color.Yellow : Color.Red);
                chart.AddItem(Markup.Escape(s.Player), Math.Round(s.WinRate, 1), color);
            }

            AnsiConsole.Write(chart);
            AnsiConsole.MarkupLine("\n[green]60%+[/]  [yellow]40-59%[/]  [red]below 40%[/]");
            Footer();
        }

        private static void ShowWinsVsDefeats(List<PlayerStats> all)
        {
            Header("WINS VS DEFEATS PER PLAYER");

            const int maxBar = 40;
            int maxBattles = 1;
            foreach (PlayerStats s in all)
            {
                if (s.TotalBattles > maxBattles) maxBattles = s.TotalBattles;
            }

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn().NoWrap());
            grid.AddColumn(new GridColumn().NoWrap().Width(maxBar + 2));
            grid.AddColumn(new GridColumn().NoWrap());
            grid.AddRow(new Markup("[bold]Player[/]"), new Markup("[bold]Battles fought[/]"), new Markup("[bold]Won / Defeated[/]"));

            foreach (PlayerStats s in all)
            {
                IRenderable bar;
                if (s.TotalBattles == 0)
                {
                    bar = new Markup("[grey]no battles yet[/]");
                }
                else
                {
                    int width = Math.Max(2, (int)Math.Round((double)maxBar * s.TotalBattles / maxBattles));
                    BreakdownChart split = new BreakdownChart { Width = width, ShowTags = false };
                    if (s.Wins > 0) split.AddItem("Won", s.Wins, Color.Green);
                    if (s.Defeats > 0) split.AddItem("Defeated", s.Defeats, Color.Red);
                    bar = split;
                }

                grid.AddRow(
                    new Markup($"[blue]{Markup.Escape(s.Player)}[/]"),
                    bar,
                    new Markup($"[green]{s.Wins}[/] / [red]{s.Defeats}[/]"));
            }

            AnsiConsole.Write(grid);
            AnsiConsole.MarkupLine("\n[green]\u2588 Won[/]   [red]\u2588 Defeated[/]");
            Footer();
        }

        private static void ShowHighestLevel(List<PlayerStats> all)
        {
            Header("HIGHEST HERO LEVEL PER PLAYER");

            double max = 1;
            foreach (PlayerStats s in all) max = Math.Max(max, s.HighestLevel);

            BarChart chart = new BarChart
            {
                Width = BarWidth,
                MaxValue = max,
                Label = "[bold]Highest hero level[/]"
            };
            foreach (PlayerStats s in all)
            {
                chart.AddItem(Markup.Escape(s.Player), s.HighestLevel, Color.Yellow);
            }

            AnsiConsole.Write(chart);
            Footer();
        }

        private static void ShowPlayersPerClass(List<PlayerStats> all)
        {
            Header("PLAYERS PER CLASS");

            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (string name in StatsManager.ClassOrder) counts[name] = 0;

            int withoutHero = 0;
            foreach (PlayerStats s in all)
            {
                if (counts.ContainsKey(s.HeroClass)) counts[s.HeroClass]++;
                else withoutHero++;
            }

            double max = 1;
            foreach (int c in counts.Values) max = Math.Max(max, c);

            Color[] colors =
            {
                Color.Red, Color.OrangeRed1, Color.Orange1,
                Color.Blue, Color.DodgerBlue1, Color.DeepSkyBlue1,
                Color.Purple, Color.Magenta1, Color.Violet
            };

            BarChart chart = new BarChart
            {
                Width = BarWidth,
                MaxValue = max,
                Label = "[bold]Number of players per class (class of their highest-level hero)[/]"
            };
            for (int i = 0; i < StatsManager.ClassOrder.Length; i++)
            {
                string name = StatsManager.ClassOrder[i];
                chart.AddItem(name, counts[name], colors[i]);
            }

            AnsiConsole.Write(chart);
            if (withoutHero > 0)
                AnsiConsole.MarkupLine($"\n[grey]{withoutHero} player(s) have not created a hero yet and are not counted.[/]");
            Footer();
        }

        private const int TablePageSize = 10;
        private const int ChartPlayers = 5;
        private const int MinBattlesForWinRate = 5;
        private const int LongestPlayerName = 15;
        private const int ChartValueWidth = 12;

        private static int chartBlocks = 10;
        private static int chartNameWidth = 12;
        private static int chartLeftWidth = 38;
        private static int chartRightWidth = 38;

        private static void ShowStatistics()
        {
            int mode = 0;
            int page = 0;
            bool open = true;

            while (open)
            {
                List<PlayerStats> all = StatsManager.LoadAll(mode);
                int tablePages = (all.Count + TablePageSize - 1) / TablePageSize;
                int pages = 1 + tablePages;
                if (page > pages - 1) page = pages - 1;

                DrawStatisticsPage(all, mode, page, pages);

                ConsoleKeyInfo key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Escape) open = false;
                else if (key.Key == ConsoleKey.LeftArrow && page > 0) page--;
                else if (key.Key == ConsoleKey.RightArrow && page < pages - 1) page++;
                else if (key.Key >= ConsoleKey.D1 && key.Key < ConsoleKey.D1 + GameConfig.DifficultyNames.Length) mode = key.Key - ConsoleKey.D1;
            }
        }

        private static string ModeColor(int mode)
        {
            if (mode == 0) return "green";
            if (mode == 1) return "gold1";
            return "red";
        }

        private static void DrawStatisticsPage(List<PlayerStats> all, int mode, int page, int pages)
        {
            AnsiConsole.Clear();
            string title = "PLAYER STATISTICS";
            if (page > 0) title = "PLAYER STATISTICS TABLE";
            AnsiConsole.Write(new Spectre.Console.Rule($"[bold cyan]{title}[/]"));

            string tabs = "";
            for (int i = 0; i < GameConfig.DifficultyNames.Length; i++)
            {
                string label = $" {i + 1} {GameConfig.DifficultyNames[i]} ";
                if (i == mode) tabs += $"[bold black on {ModeColor(i)}] \u25BA{label}[/]  ";
                else tabs += $"[grey]  {label}[/]  ";
            }
            AnsiConsole.Write(new Align(new Markup(tabs), HorizontalAlignment.Center));
            AnsiConsole.Write(new Align(new Markup($"[bold {ModeColor(mode)}]Showing {GameConfig.DifficultyNames[mode].ToUpper()} mode results[/]"), HorizontalAlignment.Center));

            string line;
            if (page == 0)
            {
                line = $"Page 1 of {pages} · top {ChartPlayers} players for each stat";
            }
            else
            {
                int first = (page - 1) * TablePageSize;
                int last = Math.Min(all.Count, first + TablePageSize);
                line = $"Page {page + 1} of {pages} · players {first + 1}-{last}, in the order their accounts were created";
            }
            AnsiConsole.Write(new Align(new Markup($"[grey]{line}[/]"), HorizontalAlignment.Center));
            AnsiConsole.WriteLine();

            if (page == 0) DrawCharts(all);
            else DrawTable(all, (page - 1) * TablePageSize);

            string keys = "1-3: mode";
            if (pages > 1) keys += "   Left/Right: page";
            AnsiConsole.MarkupLine($"\n[grey]{keys}   Esc: back[/]");
        }

        private static void DrawCharts(List<PlayerStats> all)
        {
            List<PlayerStats> fought = new List<PlayerStats>();
            foreach (PlayerStats s in all)
            {
                if (s.TotalBattles > 0) fought.Add(s);
            }

            if (fought.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]Nobody has fought in this mode yet.[/]");
                return;
            }

            SetChartSizes();

            List<string> winLines = new List<string>();
            foreach (PlayerStats s in TopPlayers(fought, p => p.Wins))
            {
                winLines.Add(ChartRow(s.Player, SplitBar(s.Wins, s.Defeats), $"{s.Wins} / {s.Defeats}"));
            }

            List<PlayerStats> enough = new List<PlayerStats>();
            foreach (PlayerStats s in fought)
            {
                if (s.TotalBattles >= MinBattlesForWinRate) enough.Add(s);
            }
            List<string> rateLines = new List<string>();
            foreach (PlayerStats s in TopPlayers(enough, p => p.WinRate))
            {
                string color = "red";
                if (s.WinRate >= 60) color = "green";
                else if (s.WinRate >= 40) color = "yellow";
                rateLines.Add(ChartRow(s.Player, ValueBar(s.WinRate, 100, color), $"{s.WinRate:0.0}%"));
            }
            if (rateLines.Count == 0) rateLines.Add($"[grey]Needs {MinBattlesForWinRate}+ battles[/]");

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn { NoWrap = true, Width = chartLeftWidth, Padding = new Padding(0, 0, 2, 0) });
            grid.AddColumn(new GridColumn { NoWrap = true, Width = chartRightWidth, Padding = new Padding(0, 0, 0, 0) });
            grid.AddRow(
                ChartPanel("WON VS DEFEATED (by wins)", winLines, chartLeftWidth),
                ChartPanel($"WIN % ({MinBattlesForWinRate}+ battles)", rateLines, chartRightWidth));
            grid.AddRow(
                ChartPanel("BATTLES", ValueChart(fought, p => p.TotalBattles, "aqua"), chartLeftWidth),
                ChartPanel("ROUNDS", ValueChart(fought, p => p.TotalRounds, "grey"), chartRightWidth));
            grid.AddRow(
                ChartPanel("TOP LEVEL", ValueChart(fought, p => p.HighestLevel, "yellow"), chartLeftWidth),
                new Markup(""));
            AnsiConsole.Write(grid);
        }

        private static void SetChartSizes()
        {
            int fullWidth = Math.Max(78, AnsiConsole.Profile.Width);
            chartLeftWidth = (fullWidth - 2) / 2;
            chartRightWidth = fullWidth - 2 - chartLeftWidth;

            int inner = chartLeftWidth - 4;
            if (inner >= LongestPlayerName + 2 + 8 + ChartValueWidth)
            {
                chartNameWidth = LongestPlayerName;
                chartBlocks = inner - chartNameWidth - 2 - ChartValueWidth;
            }
            else
            {
                chartNameWidth = 12;
                chartBlocks = 10;
            }
        }

        private static List<string> ValueChart(List<PlayerStats> players, Func<PlayerStats, double> value, string color)
        {
            List<PlayerStats> top = TopPlayers(players, value);
            double max = value(top[0]);

            List<string> lines = new List<string>();
            foreach (PlayerStats s in top)
            {
                lines.Add(ChartRow(s.Player, ValueBar(value(s), max, color), value(s).ToString("0")));
            }
            return lines;
        }

        private static List<PlayerStats> TopPlayers(List<PlayerStats> players, Func<PlayerStats, double> value)
        {
            List<PlayerStats> ranked = new List<PlayerStats>(players);
            ranked.Sort((a, b) =>
            {
                int result = value(b).CompareTo(value(a));
                if (result != 0) return result;
                return players.IndexOf(a).CompareTo(players.IndexOf(b));
            });
            if (ranked.Count > ChartPlayers) ranked.RemoveRange(ChartPlayers, ranked.Count - ChartPlayers);
            return ranked;
        }

        private static string ChartRow(string name, string bar, string value)
        {
            if (name.Length > chartNameWidth) name = name.Substring(0, chartNameWidth - 3) + "...";
            return $"[blue]{Markup.Escape(name.PadRight(chartNameWidth))}[/] {bar} {value}";
        }

        private static string ValueBar(double value, double max, string color)
        {
            if (max <= 0) max = 1;
            int filled = (int)Math.Round(chartBlocks * value / max);
            if (value > 0 && filled < 1) filled = 1;
            if (filled > chartBlocks) filled = chartBlocks;

            string bar = "";
            if (filled > 0) bar = $"[{color}]{new string('█', filled)}[/]";
            return bar + new string(' ', chartBlocks - filled);
        }

        private static string SplitBar(int wins, int defeats)
        {
            int total = wins + defeats;
            int green = 0;
            if (total > 0) green = (int)Math.Round((double)chartBlocks * wins / total);
            if (wins > 0 && green < 1) green = 1;
            if (defeats > 0 && green > chartBlocks - 1) green = chartBlocks - 1;

            string bar = "";
            if (green > 0) bar += $"[green]{new string('█', green)}[/]";
            if (green < chartBlocks) bar += $"[red]{new string('█', chartBlocks - green)}[/]";
            return bar;
        }

        private static Panel ChartPanel(string title, List<string> lines, int width)
        {
            return new Panel(new Markup(string.Join("\n", lines)))
            {
                Header = new PanelHeader($"[bold yellow]{title}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse("aqua"),
                Width = width
            };
        }

        private static void DrawTable(List<PlayerStats> all, int first)
        {
            Table table = new Table();
            table.Border(TableBorder.Rounded);
            table.AddColumn(new TableColumn("#").RightAligned());
            table.AddColumn("Player");
            table.AddColumn(new TableColumn("Won").RightAligned());
            table.AddColumn(new TableColumn("Defeated").RightAligned());
            table.AddColumn(new TableColumn("Battles").RightAligned());
            table.AddColumn(new TableColumn("Rounds").RightAligned());
            table.AddColumn(new TableColumn("Win %").RightAligned());
            table.AddColumn(new TableColumn("Defeat %").RightAligned());
            table.AddColumn(new TableColumn("Top Level").RightAligned());
            table.AddColumn("Class");

            int last = Math.Min(all.Count, first + TablePageSize);
            for (int i = first; i < last; i++)
            {
                PlayerStats s = all[i];
                table.AddRow(
                    $"[grey]{i + 1}[/]",
                    $"[blue]{Markup.Escape(s.Player)}[/]",
                    $"[green]{s.Wins}[/]",
                    $"[red]{s.Defeats}[/]",
                    s.TotalBattles.ToString(),
                    s.TotalRounds.ToString(),
                    $"{s.WinRate:0.0}",
                    $"{s.DefeatRate:0.0}",
                    s.HighestLevel.ToString(),
                    Markup.Escape(s.HeroClass));
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("\n[grey]Players with no battles in this mode show 0.[/]");
        }
    }
}
