using System.Text;
using OOP_final_project.Core;
using Spectre.Console;

namespace OOP_final_project.UI
{
    // Title screen and main menus
    internal static class TitleScreen
    {
        private static readonly string[] AdminMainLabels = { "Admin mode", "Change password", "Log out", "Exit" };
        private static readonly string[] PlayerMainLabels = { "Campaign mode", "How to play", "Battle history", "Settings", "Exit" };
        private static readonly string[] CampaignLabels = { "Start new game", "Load save slot", "Back to main menu" };
        private static readonly string[] AdminLabels =
        {
            "View battle logs", "System diagnostics", "Developer sandbox", "Hazard configurator", "Dataset inspector", "Player statistics",
            "Back to main menu"
        };

        private static readonly (string Text, string Color)[] TitleParts =
        {
            ("TURN", "cyan1"),
            ("BASED", "cyan1"),
            ("RPG", "gold1")
        };

        private static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            ['A'] = new[] { " ███ ", "█   █", "█████", "█   █", "█   █" },
            ['B'] = new[] { "████ ", "█   █", "████ ", "█   █", "████ " },
            ['C'] = new[] { " ████", "█    ", "█    ", "█    ", " ████" },
            ['D'] = new[] { "████ ", "█   █", "█   █", "█   █", "████ " },
            ['E'] = new[] { "█████", "█    ", "████ ", "█    ", "█████" },
            ['F'] = new[] { "█████", "█    ", "████ ", "█    ", "█    " },
            ['G'] = new[] { " ████", "█    ", "█  ██", "█   █", " ███ " },
            ['H'] = new[] { "█   █", "█   █", "█████", "█   █", "█   █" },
            ['I'] = new[] { "█████", "  █  ", "  █  ", "  █  ", "█████" },
            ['K'] = new[] { "█   █", "█  █ ", "███  ", "█  █ ", "█   █" },
            ['L'] = new[] { "█    ", "█    ", "█    ", "█    ", "█████" },
            ['M'] = new[] { "█   █", "██ ██", "█ █ █", "█   █", "█   █" },
            ['N'] = new[] { "█   █", "██  █", "█ █ █", "█  ██", "█   █" },
            ['O'] = new[] { " ███ ", "█   █", "█   █", "█   █", " ███ " },
            ['P'] = new[] { "████ ", "█   █", "████ ", "█    ", "█    " },
            ['R'] = new[] { "████ ", "█   █", "████ ", "█  █ ", "█   █" },
            ['S'] = new[] { " ████", "█    ", " ███ ", "    █", "████ " },
            ['T'] = new[] { "█████", "  █  ", "  █  ", "  █  ", "  █  " },
            ['U'] = new[] { "█   █", "█   █", "█   █", "█   █", " ███ " },
            ['V'] = new[] { "█   █", "█   █", "█   █", " █ █ ", "  █  " },
            ['W'] = new[] { "█   █", "█   █", "█ █ █", "██ ██", "█   █" },
            ['Y'] = new[] { "█   █", " █ █ ", "  █  ", "  █  ", "  █  " }
        };

        public static int Show(int startIndex = 0)
        {
            string[] labels = AuthManager.IsAdmin ? AdminMainLabels : PlayerMainLabels;
            return SplitMenu.Show("MAIN MENU", labels, null, null, DrawBanner, startIndex, -1);
        }

        public static int ShowCampaignMenu()
        {
            return SplitMenu.Show("CAMPAIGN MODE", CampaignLabels, "DETAILS", CampaignInfo, DrawBanner, 0, 2);
        }

        public static int ShowAdminMenu(int startIndex = 0)
        {
            return SplitMenu.Show("ADMIN MODE", AdminLabels, "DETAILS", AdminOptionInfo, DrawBanner, startIndex, AdminLabels.Length - 1);
        }

        public static void DrawBanner()
        {
            AnsiConsole.WriteLine();

            string[] rows = BuildBlock();
            if (rows != null && SafeWidth() >= 80)
            {
                AnsiConsole.Write(Align.Center(new Markup(string.Join("\n", rows))));
            }
            else
            {
                StringBuilder sb = new StringBuilder();
                foreach (var part in TitleParts) sb.Append($"[bold {part.Color}]{Markup.Escape(part.Text)}[/] ");
                AnsiConsole.Write(Align.Center(new Markup(sb.ToString().TrimEnd())));
            }
            AnsiConsole.Write(new Spectre.Console.Rule { Style = Style.Parse("grey") });
        }

        private static string[] BuildBlock()
        {
            string[] rows = { "", "", "", "", "" };

            for (int p = 0; p < TitleParts.Length; p++)
            {
                string[] partRows = { "", "", "", "", "" };

                foreach (char ch in TitleParts[p].Text.ToUpper())
                {
                    string[] glyph;
                    if (!Font.TryGetValue(ch, out glyph)) return null;
                    for (int r = 0; r < 5; r++) partRows[r] += glyph[r] + " ";
                }

                for (int r = 0; r < 5; r++)
                {
                    rows[r] += $"[{TitleParts[p].Color}]{partRows[r]}[/]";
                    if (p < TitleParts.Length - 1) rows[r] += "   ";
                }
            }
            return rows;
        }

        private static readonly string[] HowToPlayLabels =
        {
            "The journey", "Controls", "Classes", "Combat", "Stages", "Checkpoints", "Town Hub", "Back"
        };

        public static void ShowHowToPlay()
        {
            int index = 0;
            while (true)
            {
                index = SplitMenu.Show("HOW TO PLAY", HowToPlayLabels, "DETAILS", HowToPlayTopic, DrawBanner, index, HowToPlayLabels.Length - 1);
                if (index >= HowToPlayLabels.Length - 1) return;
            }
        }

        private static string HowToPlayTopic(int i)
        {
            switch (i)
            {
                case 0:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]The Journey[/]",
                        "",
                        "Five lands lie ahead, each harsher than the last.\n",
                        "A guardian waits at the end of every stretch, and only its fall opens the way forward.\n",
                        "Walk carefully, and walk stronger each time."
                    });
                case 1:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Controls[/]",
                        "",
                        "[cyan]Up/Down[/]     move",
                        "[cyan]Enter[/]       select",
                        "[cyan]Esc[/]         go back",
                        "[cyan]Number keys[/] jump to an option"
                    });
                case 2:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Classes[/]",
                        "",
                        "[cyan]Warrior[/]  strong basic attacks.",
                        "[cyan]Mage[/]     weak basic attacks, powerful skills",
                        "           that cost MP.",
                        "[cyan]Rogue[/]    high critical chance and bleeding",
                        "           attacks.",
                        "",
                        "New skills unlock as you level up."
                    });
                case 3:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Combat[/]",
                        "",
                        "Each round, pick one action:",
                        "[cyan]Attack[/]   a basic hit, free to use.",
                        "[cyan]Skill[/]    a stronger move that costs MP.",
                        "[cyan]Item[/]     use a potion from your bag.",
                        "[cyan]Defend[/]   take less damage and recover MP.",
                        "",
                        "Some enemies cause poison, burn, bleed or",
                        "frostbite. They wear off after the fight",
                        ", or you can cure them with an Antidote."
                    });
                case 4:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Stages[/]",
                        "",
                        "Each stage lets you fight the enemy, rest,",
                        " explore, use an item, or return to town.",
                        "",
                        "[cyan]Rest[/]     recovers some HP and MP. Limited to 3 chances",
                       
                        "[cyan]Explore[/]  three routes with different risks and",
                        "         rewards.",
                       
                    });
                case 5:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Checkpoints[/]",
                        "",
                        "Some stages are checkpoints, and your progress",
                        "is saved there.",
                        "If you return to town anywhere else, or lose a",
                        "fight, you go back to the last checkpoint.",
                        "After a defeat your HP and MP are restored."
                    });
                case 6:
                    return string.Join("\n", new[]
                    {
                        "[bold yellow]Town Hub[/]",
                        "",
                        "[cyan]Antoinette[/]  buy potions.",
                        "[cyan]Jules[/]       enhance your weapon (limited per area).",
                        "[cyan]The Banker[/]  keep gold safe if you are defeated.",
                        "[cyan]The Inn[/]     restore HP and MP for gold.",
                        "[cyan]Save Game[/]   save your progress to a slot."
                    });
                default:
                    return "[bold]Back[/]\n\n[grey]Return to the main menu.[/]";
            }
        }

        private static string AdminOptionInfo(int i)
        {
            int battles = FileManager.GetRecentBattles(int.MaxValue).Length;
            int hazardsOn = 0;
            for (int a = 2; a <= 5; a++) if (GameConfig.IsHazardEnabled(a)) hazardsOn++;
            string status = GameConfig.StatusEffectsEnabled ? "[green]ON[/]" : "[red]OFF[/]";

            switch (i)
            {
                case 0:
                    return string.Join("\n", new[]
                    {
                        "[bold]View all stored battle logs[/]",
                        "",
                        $"[cyan]Battles recorded[/]  {battles}",
                        "",
                        "[grey]Shows the full battle_history.txt.[/]",
                        "[grey]You can clear it afterwards.[/]"
                    });
                case 1:
                    return string.Join("\n", new[]
                    {
                        "[bold]System diagnostics[/]",
                        "",
                        "[cyan]Difficulty[/]      [yellow]Per hero[/]",
                        $"[cyan]Area hazards[/]    {hazardsOn}/4 active",
                        $"[cyan]Status effects[/]  {status}"
                    });
                case 2:
                    return string.Join("\n", new[]
                    {
                        "[bold]Developer sandbox[/]",
                        "",
                        "Uses a temporary test hero:",
                        "- teleport to any stage",
                        "- Stats Boost cheat",
                        "- set the hero level",
                        "[grey]Never saved, never counted.[/]"
                    });

                case 3:
                    return string.Join("\n", new[]
                    {
                        "[bold]Environment hazard configurator[/]",
                        "",
                        $"[cyan]Area hazards[/]    {hazardsOn}/4 active",
                        $"[cyan]Status effects[/]  {status}",
                        "",
                        "[grey]Switch hazards on or off per area.[/]"
                    });
                case 4:
                    return string.Join("\n", new[]
                    {
                        "[bold]Simulation dataset inspector[/]",
                        "",
                        "- enemy templates per area",
                        "- player accounts and saves",
                        "- delete saves or accounts",
                        "- restore the default rules",
                        "",
                        $"[cyan]Players[/]  {AuthManager.GetPlayerNames().Count} registered"
                    });
                case 5:
                    return string.Join("\n", new[]
                    {
                        "[bold]Player statistics & charts[/]",
                        "",
                        "- win rate, wins vs defeats",
                        "- highest stage and level",
                        "- players per class",
                        "",
                        $"[cyan]Players[/]  {AuthManager.GetPlayerNames().Count} registered"
                    });
                default:
                    return "[bold]Return to the main menu[/]";
            }
        }

        private static string CampaignInfo(int i)
        {
            List<string> lines = new List<string>();

            if (i == 0)
            {
                lines.Add("[bold]Create a new hero[/]");
                lines.Add("");
                lines.Add("1. Enter a name");
                lines.Add("2. Choose a class");
                lines.Add("3. Choose a difficulty (permanent)");
                lines.Add("4. Pick a save slot");
            }
            else if (i == 1)
            {
                lines.Add("[bold]Continue a saved hero[/]");
                lines.Add("");
                lines.AddRange(SlotLines());
            }
            else
            {
                lines.Add("[bold]Return to the main menu[/]");
            }
            return string.Join("\n", lines);
        }

        private static List<string> SlotLines()
        {
            List<string> lines = new List<string>();
            for (int s = 1; s <= 5; s++)
            {
                SlotInfo info = FileManager.GetSlotInfo(s);
                if (!info.Exists) lines.Add($"[grey]{s}  Empty slot[/]");
                else if (info.Corrupted) lines.Add($"[yellow]{s}  Corrupted slot[/]");
                else
                {
                    lines.Add($"[yellow]{s}[/]  [blue]{Markup.Escape(Cut(info.Name, 10))}[/] {Markup.Escape(Cut(info.ClassName, 8))}  " +
                              $"Lv{Markup.Escape(info.Level)}  St{Markup.Escape(info.Stage)}");
                }
            }
            return lines;
        }

        private static string Cut(string text, int max)
        {
            if (text == null) return "";
            return text.Length <= max ? text : text.Substring(0, max - 3) + "...";
        }

        private static int SafeWidth()
        {
            try { return Console.WindowWidth; }
            catch { return 120; }
        }
    }
}
