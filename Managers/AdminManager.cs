using OOP_final_project.Characters;
using OOP_final_project.Combat;
using OOP_final_project.Core;
using OOP_final_project.UI;
using Spectre.Console;

namespace OOP_final_project.Managers
{
    // Admin mode features
    internal static class AdminManager
    {
        public static void RunAdminMenu()
        {
            if (!AuthManager.IsAdmin)
            {
                AnsiConsole.MarkupLine("\n[red][[Error]]: Access denied. Admin Mode is only for the admin account.[/]");
                UIHelper.Pause();
                return;
            }

            bool adm = true;
            int adminIndex = 0;
            while (adm)
            {
                adminIndex = TitleScreen.ShowAdminMenu(adminIndex);

                if (adminIndex == 0) ViewBattleLogs();
                else if (adminIndex == 1) RunDiagnostics();
                else if (adminIndex == 2) RunDevSandbox();
                else if (adminIndex == 3) RunHazardMenu();
                else if (adminIndex == 4) RunDatasetMenu();
                else if (adminIndex == 5) PlayerStatsMenu.Run();
                else if (adminIndex == 6) adm = false;
            }
        }

        private static void ViewBattleLogs()
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]BATTLE LOGS INSPECTION[/]"));
            FileManager.ViewBattleHistory();
            UIHelper.Pause();

            if (FileManager.GetRecentBattles(int.MaxValue).Length == 0) return;

            WipeBattleHistory();
        }

        private static void WipeBattleHistory()
        {
            bool sure = UIHelper.Confirm(
                "WIPE BATTLE HISTORY",
                "Clear every stored battle log? This cannot be undone.",
                "Yes, clear the history",
                "No, keep it",
                true);
            if (!sure) return;

            try
            {
                System.IO.File.WriteAllText("battle_history.txt", string.Empty);
                AnsiConsole.MarkupLine("\n[green][[Success]]: Battle history logs wiped.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error]]: {Markup.Escape(ex.Message)}[/]");
            }
            UIHelper.Pause();
        }

        private static void RunDiagnostics()
        {
            AnsiConsole.Clear();

            Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.Title = new TableTitle("[yellow]SYSTEM DIAGNOSTICS[/]");
            table.AddColumn(new TableColumn("[white]Check[/]"));
            table.AddColumn(new TableColumn("[white]Status[/]"));
            table.AddColumn(new TableColumn("[white]Details[/]"));

            if (System.IO.File.Exists("game_config.txt"))
                table.AddRow("Settings file", "[green]OK[/]", "game_config.txt found");
            else
                table.AddRow("Settings file", "[yellow]Not created yet[/]", "Default settings are in use. The file is written when a setting changes.");

            List<string> players = AuthManager.GetPlayerNames();
            table.AddRow("Player accounts", $"[green]{players.Count}[/]", "registered (each has its own folder: players\\<name>)");

            int used = 0;
            int corrupted = 0;
            foreach (string name in players)
            {
                AsPlayer(name, () =>
                {
                    for (int slot = 1; slot <= 5; slot++)
                    {
                        if (!FileManager.SlotHasData(slot)) continue;
                        used++;
                        if (FileManager.GetSlotInfo(slot).Corrupted) corrupted++;
                    }
                });
            }
            if (corrupted == 0)
                table.AddRow("Save slots", "[green]OK[/]", $"{used} save(s) used, all readable");
            else
                table.AddRow("Save slots", $"[red]{corrupted} corrupted[/]", "Delete them from Dataset Inspector > Delete One Slot");

            try
            {
                int entries = 0;
                if (System.IO.File.Exists("battle_history.txt")) entries = FileManager.ReadLines("battle_history.txt").Length;
                table.AddRow("Battle log", "[green]OK[/]", $"{entries} entries");
            }
            catch (Exception ex)
            {
                table.AddRow("Battle log", "[red]Unreadable[/]", Markup.Escape(ex.Message));
            }

            table.AddRow("Item catalog", "[green]OK[/]", $"{ItemFactory.All.Length} items, carry limit {ItemFactory.CarryLimit} per item");

            table.AddRow("Difficulty", "[yellow]Per hero[/]", "chosen at character creation, cannot be changed");

            int hazardsOn = 0;
            for (int a = 2; a <= 5; a++)
            {
                if (GameConfig.IsHazardEnabled(a)) hazardsOn++;
            }
            table.AddRow("Area hazards", $"[yellow]{hazardsOn}/4[/]", "Caves, Tundra, Desert, Volcanic");
            table.AddRow("Status effects", StateText(GameConfig.StatusEffectsEnabled), "Poison / Burn / Bleed / Frostbite / Stun (enemy hits and hero skills)");

            AnsiConsole.Write(table);
            UIHelper.Pause();
        }

        private static string StateText(bool on)
        {
            if (on) return "[green]ON[/]";
            return "[red]OFF[/]";
        }

        private static void RunHazardMenu()
        {
            string[] headers = { "#", "Area", "Hazard", "Effect (player only)", "Status" };
            int index = 0;

            while (true)
            {
                List<string[]> rows = new List<string[]>();

                for (int a = 2; a <= 5; a++)
                {
                    Arena ar = Arena.ForArea(a);
                    rows.Add(new string[] {
                        $"[yellow]{a - 1}[/]",
                        ar.AreaName,
                        $"[{ar.Color}]{Markup.Escape(ar.HazardName)}[/]",
                        Markup.Escape(ar.Description),
                        StateText(ar.Enabled) });
                }

                rows.Add(new string[] { "[yellow]5[/]", "Status effects", "", "Poison / Burn / Bleed / Frostbite / Stun", StateText(GameConfig.StatusEffectsEnabled) });
                rows.Add(new string[] { "[yellow]6[/]", "Enable all", "", "", "" });
                rows.Add(new string[] { "[yellow]7[/]", "Disable all", "", "", "" });
                rows.Add(new string[] { "[yellow]8[/]", "Back", "", "", "" });
                int backRow = rows.Count - 1;

                index = MenuUI.ShowTable(
                    "ENVIRONMENT HAZARDS",
                    headers, rows, null, null,
                    "[grey]Enter flips the highlighted row between ON and OFF. Changes are saved at once.[/]",
                    index, backRow);

                if (index == backRow) return;

                if (index <= 3)
                {
                    int area = index + 2;
                    GameConfig.SetHazard(area, !GameConfig.IsHazardEnabled(area));
                }
                else if (index == 4) GameConfig.StatusEffectsEnabled = !GameConfig.StatusEffectsEnabled;
                else if (index == 5) { GameConfig.SetAllHazards(true); GameConfig.StatusEffectsEnabled = true; }
                else if (index == 6) { GameConfig.SetAllHazards(false); GameConfig.StatusEffectsEnabled = false; }

                GameConfig.Save();
            }
        }

        private static void RunDatasetMenu()
        {
            string[] labels = {
                "Enemy templates",
                "Player accounts",
                "Player save slots",
                "Delete one slot",
                "Delete an account",
                "Restore defaults",
                "Back"
            };
            int index = 0;
            bool open = true;

            while (open)
            {
                index = SplitMenu.Show(
                    "DATASET",
                    labels,
                    "DETAILS",
                    DatasetInfo,
                    () => AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]DATASET INSPECTOR & RESET[/]")),
                    index,
                    labels.Length - 1);

                if (index == 0) InspectEnemyTemplates();
                else if (index == 1) InspectPlayerAccounts();
                else if (index == 2) InspectPlayerSlots();
                else if (index == 3) DeleteOneSlot();
                else if (index == 4) DeletePlayerAccount();
                else if (index == 5)
                {
                    bool restore = UIHelper.Confirm(
                        "RESTORE DEFAULTS",
                        "Switch every hazard and status effect back ON?",
                        "Yes, restore defaults",
                        "No, keep current rules",
                        true);
                    if (restore)
                    {
                        GameConfig.ResetToDefaults();
                        AnsiConsole.MarkupLine("\n[green][[Success]]: Default rules restored.[/]");
                        UIHelper.Pause();
                    }
                }
                else if (index == 6) open = false;
            }
        }

        private static string DatasetInfo(int row)
        {
            if (row == 0)
                return $"[cyan]Enemy roster of one area[/]\nStats at the first stage each enemy\nappears.\n\n[grey]Difficulty: {GameConfig.DifficultyName} ({GameConfig.Multiplier:0.0#}x)[/]";

            if (row == 1)
            {
                List<string> players = AuthManager.GetPlayerNames();
                int used = 0;
                foreach (string name in players) used += FileManager.CountSavedSlotsFor(name);
                return $"[cyan]Registered players:[/] {players.Count}\n[cyan]Save slots used:[/] {used}/{players.Count * 5}\n\n[grey]The admin account is not listed.[/]";
            }

            if (row == 2) return "[cyan]View the 5 save slots of one player[/]\n\n[grey]Read-only.[/]";
            if (row == 3) return "[red]Deletes ONE save file of a player.[/]\n[red]This cannot be undone.[/]\n\n[grey]You will be asked to confirm.[/]";
            if (row == 4) return "[red]Deletes a player account and ALL[/]\n[red]of their saves. Cannot be undone.[/]\n\n[grey]You will be asked to confirm.[/]";
            if (row == 5) return "[yellow]Every hazard and status effect[/]\n[yellow]back ON.[/]\n\n[grey]You will be asked to confirm.[/]";
            return "[cyan]Back to the admin menu[/]";
        }

        private static void AsPlayer(string player, Action action)
        {
            string before = FileManager.CurrentOwner;
            FileManager.CurrentOwner = player;
            try
            {
                action();
            }
            finally
            {
                FileManager.CurrentOwner = before;
            }
        }

        private static string[] LatestSaveCells(string player, bool withStage)
        {
            string[] cells = { "[grey]-[/]", "" };

            AsPlayer(player, () =>
            {
                int last = FileManager.GetLastSavedSlot();
                if (last == 0) return;

                SlotInfo info = FileManager.GetSlotInfo(last);
                if (info.Corrupted) cells[0] = "[yellow]corrupted[/]";
                else
                {
                    cells[0] = $"{Markup.Escape(info.Name)} the {Markup.Escape(info.ClassName)}  Lv {Markup.Escape(info.Level)}";
                    if (withStage) cells[0] += $"  Stage {Markup.Escape(info.Stage)}";
                }
                cells[1] = Markup.Escape(info.Saved);
            });

            return cells;
        }

        private static string ChoosePlayer(string title, bool dangerous = false)
        {
            List<string> players = AuthManager.GetPlayerNames();
            if (players.Count == 0)
            {
                AnsiConsole.MarkupLine("\n[yellow]No player accounts have been registered yet.[/]");
                UIHelper.Pause();
                return null;
            }

            string[] headers = { "Player", "Saves", "Latest hero", "Latest saved" };
            bool[] align = { false, true, false, false };

            List<string[]> rows = new List<string[]>();
            foreach (string name in players)
            {
                string[] latest = LatestSaveCells(name, false);

                string saved = "[grey]-[/]";
                if (latest[1] != "") saved = $"[grey]{latest[1]}[/]";

                rows.Add(new string[] { $"[blue]{Markup.Escape(name)}[/]", $"{FileManager.CountSavedSlotsFor(name)}/5", latest[0], saved });
            }
            rows.Add(new string[] { "[grey]Cancel[/]", "", "", "" });

            string shownTitle = Markup.Escape(title);
            if (dangerous) shownTitle = $"[red]{shownTitle}[/]";

            int pick = MenuUI.ShowTable(shownTitle, headers, rows, align, null, null, 0, rows.Count - 1);
            if (pick < 0 || pick >= players.Count) return null;
            return players[pick];
        }

        private static void InspectPlayerAccounts()
        {
            List<string> players = AuthManager.GetPlayerNames();

            AnsiConsole.Clear();

            if (players.Count == 0)
            {
                AnsiConsole.MarkupLine("\n[yellow]No player accounts have been registered yet.[/]");
                UIHelper.Pause();
                return;
            }

            int newest = -1;
            DateTime newestTime = DateTime.MinValue;
            for (int i = 0; i < players.Count; i++)
            {
                DateTime savedAt = DateTime.MinValue;
                AsPlayer(players[i], () => savedAt = FileManager.GetLastSavedTime());
                if (savedAt > newestTime)
                {
                    newest = i;
                    newestTime = savedAt;
                }
            }

            Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.Title = new TableTitle("[yellow]PLAYER ACCOUNTS[/]");
            table.AddColumn(new TableColumn("[white]#[/]"));
            table.AddColumn(new TableColumn("[white]Player[/]"));
            table.AddColumn(new TableColumn("[white]Saves[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]Latest hero[/]"));
            table.AddColumn(new TableColumn("[white]Latest saved[/]"));

            for (int i = 0; i < players.Count; i++)
            {
                string name = players[i];
                string[] latest = LatestSaveCells(name, true);

                string saved = "[grey]-[/]";
                if (latest[1] != "")
                {
                    if (i == newest) saved = $"{latest[1]} [yellow]★[/]";
                    else saved = $"[grey]{latest[1]}[/]";
                }

                table.AddRow($"[yellow]{i + 1}[/]", $"[blue]{Markup.Escape(name)}[/]", $"{FileManager.CountSavedSlotsFor(name)}/5", latest[0], saved);
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine($"\n[grey]{players.Count} player account(s) · ★ = most recent save · the admin account is not listed.[/]");
            UIHelper.Pause();
        }

        private static void InspectPlayerSlots()
        {
            string player = ChoosePlayer("INSPECT SAVE SLOTS — CHOOSE A PLAYER");
            if (player == null) return;

            AnsiConsole.Clear();
            AsPlayer(player, () => SlotMenu.Print($"SAVE SLOTS OF {player.ToUpper()}"));
            UIHelper.Pause();
        }

        private static void DeleteOneSlot()
        {
            string player = ChoosePlayer("DELETE A SAVE SLOT — CHOOSE A PLAYER", true);
            if (player == null) return;

            int slot = 0;
            AsPlayer(player, () => slot = SlotMenu.Pick($"SELECT THE SLOT TO DELETE ({player})"));
            if (slot == 0) return;

            bool hasData = false;
            AsPlayer(player, () => hasData = FileManager.SlotHasData(slot));
            if (!hasData)
            {
                AnsiConsole.MarkupLine("\n[yellow]That slot is already empty.[/]");
                UIHelper.Pause();
                return;
            }

            bool sure = UIHelper.Confirm(
                "DELETE SAVE SLOT",
                $"Delete Slot {slot} of {player}? This cannot be undone.",
                "Yes, delete it",
                "No, keep it",
                true);

            bool deleted = false;
            if (sure) AsPlayer(player, () => deleted = FileManager.DeleteSlot(slot));

            if (deleted)
            {
                AnsiConsole.MarkupLine($"\n[green][[Success]]: Slot {slot} of {Markup.Escape(player)} deleted.[/]");
                UIHelper.Pause();
            }
        }

        private static void DeletePlayerAccount()
        {
            string player = ChoosePlayer("DELETE AN ACCOUNT — CHOOSE A PLAYER", true);
            if (player == null) return;

            bool sure = UIHelper.Confirm(
                "DELETE ACCOUNT",
                $"Delete the account '{player}' and ALL of their saves? This cannot be undone.",
                "Yes, delete the account",
                "No, keep the account",
                true);
            if (!sure) return;

            string problem;
            if (AuthManager.DeletePlayer(player, out problem))
            {
                AnsiConsole.MarkupLine($"\n[green][[Success]]: Account '{Markup.Escape(player)}' and its saves were deleted.[/]");
            }
            else
            {
                AnsiConsole.MarkupLine($"\n[red][[Error]]: Could not delete '{Markup.Escape(player)}': {Markup.Escape(problem)}[/]");
                AnsiConsole.MarkupLine("[grey]The account was kept. Close anything using that player's folder (File Explorer, OneDrive) and try again.[/]");
            }
            UIHelper.Pause();
        }

        private static void InspectEnemyTemplates()
        {
            string[] areaNames = { "Forest", "Caves", "Tundra", "Desert", "Volcanic" };
            string[] bossNames = { "Ogre King", "Gargoyle Lord", "Frost Giant Monarch", "Pharaoh Lich", "Infernal Arch-Dragon" };

            List<string[]> areaRows = new List<string[]>();
            for (int a = 1; a <= 5; a++)
            {
                areaRows.Add(new string[] {
                    $"[yellow]{a}[/]",
                    areaNames[a - 1],
                    $"{((a - 1) * 20) + 1} - {a * 20}",
                    bossNames[a - 1],
                    Markup.Escape(Arena.ForArea(a).ShortLabel) });
            }
            areaRows.Add(new string[] { "[grey]6[/]", "Cancel", "", "", "" });

            string[] areaHeaders = { "#", "Area", "Stages", "Boss", "Hazard" };
            int areaPick = MenuUI.ShowTable(
                "INSPECT ENEMY TEMPLATES — CHOOSE AREA",
                areaHeaders, areaRows, null, null, null,
                0, areaRows.Count - 1);

            if (areaPick < 0 || areaPick >= 5) return;
            int area = areaPick + 1;

            int baseStage = ((area - 1) * 20) + 1;
            Dictionary<string, Enemy> templates = new Dictionary<string, Enemy>();
            Dictionary<string, int> firstStage = new Dictionary<string, int>();
            List<string> order = new List<string>();

            for (int s = baseStage; s < baseStage + 20; s++)
            {
                for (int tries = 0; tries < 3; tries++)
                {
                    Enemy e = CombatManager.GetEnemyForStage(s);
                    string key = e.GetType().Name;
                    if (!templates.ContainsKey(key))
                    {
                        templates[key] = e;
                        firstStage[key] = s;
                        order.Add(key);
                    }
                }
            }

            AnsiConsole.Clear();

            Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
            table.Title = new TableTitle($"[yellow]AREA {area}: {areaNames[area - 1].ToUpper()}[/]   [grey]{GameConfig.DifficultyName} ({GameConfig.Multiplier:0.0#}x)[/]");
            table.AddColumn(new TableColumn("[white]Stage[/]"));
            table.AddColumn(new TableColumn("[white]Enemy[/]"));
            table.AddColumn(new TableColumn("[white]HP[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]ATK[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]DEF[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]SPD[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]EXP[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]Gold[/]").RightAligned());
            table.AddColumn(new TableColumn("[white]Status Attack[/]"));

            foreach (string key in order)
            {
                Enemy e = templates[key];

                string enemyName = Markup.Escape(e.Name);
                if (e.Name.Contains("Boss")) enemyName = $"[magenta]{enemyName}[/]";

                table.AddRow(
                    $"[grey]{firstStage[key]}[/]",
                    enemyName,
                    e.MaxHealth.ToString(),
                    e.AttackPower.ToString(),
                    e.DefensePower.ToString(),
                    e.Speed.ToString(),
                    e.ExpReward.ToString(),
                    $"[yellow]{e.GoldReward:N0}g[/]",
                    e.DescribeStatus());
            }
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[grey]Stats are shown at the first stage each enemy appears. Bosses in magenta.[/]");
            UIHelper.Pause();
        }

        private static void RunDevSandbox()
        {
            string[] classLabels = { "Warrior", "Mage", "Rogue", "Cancel" };

            int classPick = HighlightMenu.Show(
                "DEVELOPER SANDBOX",
                classLabels,
                null,
                () => AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]DEVELOPER SANDBOX[/]")),
                0,
                3,
                subtitle: "Create a temporary test hero (it is never saved)");

            Hero hero;
            if (classPick == 0) hero = new Warrior("Tester");
            else if (classPick == 1) hero = new Mage("Tester");
            else if (classPick == 2) hero = new Rogue("Tester");
            else return;

            string[] labels =
            {
                "Play with this hero", "Stage teleporter", "Stats boost", "Set hero level",
                "Full heal", "Give all potions", "Set gold", "Unlock all areas", "Back to admin menu"
            };
            string[] tags =
            {
                "town, stages and combat", "preview a stage's enemy", "+10,000 gold, +50 Atk", "tests class promotion",
                "HP, MP, no status effects", "fills the bag", "choose an amount", "all 5 areas open", ""
            };

            SandboxSession.Reset();

            string message = "";
            bool run = true;
            while (run)
            {
                string shown = message;
                message = "";

                int pick = HighlightMenu.Show(
                    "SANDBOX OPTIONS",
                    labels,
                    tags,
                    () => DrawSandboxHeader(hero, shown),
                    0,
                    8);

                if (pick == 0)
                {
                    CampaignManager.PlaySandbox(ref hero);
                    message = "[green]Back in the sandbox. Nothing from the test run was saved.[/]";
                }
                else if (pick == 1)
                {
                    int target = AnsiConsole.Prompt(
                        new TextPrompt<int>("Target stage ([yellow]1 to 100[/]):")
                            .DefaultValue(hero.CurrentStage)
                            .Validate(n =>
                            {
                                if (n >= 1 && n <= 100) return ValidationResult.Success();
                                return ValidationResult.Error("[red]Enter a stage from 1 to 100.[/]");
                            }));

                    int area = ((target - 1) / 20) + 1;
                    Enemy preview = CombatManager.GetEnemyForStage(target);
                    int oldStage = hero.CurrentStage;

                    hero.CurrentStage = target;
                    if (area > hero.HighestUnlockedArea) hero.HighestUnlockedArea = area;

                    message = $"[green]Warped from Stage {oldStage} to Stage {target} (Area {area}).[/]\n" +
                              $"[white]Enemy there:[/] [bold magenta]{Markup.Escape(preview.Name)}[/] [grey](HP {preview.MaxHealth}, Atk {preview.AttackPower}, Def {preview.DefensePower})[/]";
                }
                else if (pick == 2)
                {
                    int oldGold = hero.Gold;
                    int oldAttack = hero.AttackPower;

                    hero.Gold += 10000;
                    hero.AttackPower += 50;
                    hero.Health = hero.MaxHealth;
                    hero.Mana = hero.MaxMana;

                    message = $"[green]Gold {oldGold} → {hero.Gold}, Attack {oldAttack} → {hero.AttackPower}. HP and MP restored.[/]";
                }
                else if (pick == 3)
                {
                    if (hero.Level >= 100)
                    {
                        message = "[red]The test hero is already at the maximum level (100).[/]";
                    }
                    else
                    {
                        int minLevel = hero.Level + 1;
                        int lvl = AnsiConsole.Prompt(
                            new TextPrompt<int>($"Target level ([yellow]{minLevel} to 100[/]):")
                                .DefaultValue(minLevel)
                                .Validate(n =>
                                {
                                    if (n >= minLevel && n <= 100) return ValidationResult.Success();
                                    return ValidationResult.Error($"[red]Enter a level from {minLevel} to 100.[/]");
                                }));

                        int oldLevel = hero.Level;
                        string oldClass = hero.GetType().Name;

                        hero.SetLevelForTesting(lvl);
                        hero = CampaignManager.Promote(hero);
                        hero.Health = hero.MaxHealth;
                        hero.Mana = hero.MaxMana;

                        message = $"[green]Level {oldLevel} → {hero.Level}: {oldClass} → {hero.GetType().Name}.[/]";
                    }
                }
                else if (pick == 4)
                {
                    hero.Health = hero.MaxHealth;
                    hero.Mana = hero.MaxMana;
                    hero.ClearStatusEffects();
                    message = "[green]HP and MP restored, status effects removed.[/]";
                }
                else if (pick == 5)
                {
                    foreach (ItemDefinition def in ItemFactory.All)
                    {
                        for (int n = hero.CountItem(def.Key); n < ItemFactory.CarryLimit; n++) hero.AddItem(def.Key);
                    }
                    message = $"[green]The bag now holds {ItemFactory.CarryLimit} of every potion.[/]";
                }
                else if (pick == 6)
                {
                    int newGold = AnsiConsole.Prompt(
                        new TextPrompt<int>("New gold amount ([yellow]0 to 1,000,000[/]):")
                            .DefaultValue(hero.Gold)
                            .Validate(n =>
                            {
                                if (n >= 0 && n <= 1000000) return ValidationResult.Success();
                                return ValidationResult.Error("[red]Enter an amount from 0 to 1,000,000.[/]");
                            }));

                    int before = hero.Gold;
                    hero.Gold = newGold;
                    message = $"[green]Gold {before} → {hero.Gold}.[/]";
                }
                else if (pick == 7)
                {
                    hero.HighestUnlockedArea = 5;
                    message = "[green]All 5 areas are unlocked.[/]";
                }
                else if (pick == 8)
                {
                    run = false;
                    ShowSandboxSummary();
                }
            }
        }

        private static void ShowSandboxSummary()
        {
            if (SandboxSession.Wins + SandboxSession.Defeats == 0) return;

            string text =
                $"[cyan]Battles won[/]     [green]{SandboxSession.Wins}[/]\n" +
                $"[cyan]Battles lost[/]    [red]{SandboxSession.Defeats}[/]\n" +
                $"[cyan]Rounds fought[/]   {SandboxSession.TotalRounds}\n" +
                $"[cyan]Highest stage[/]   {SandboxSession.HighestStage}\n\n" +
                "[grey]These numbers are not saved anywhere.[/]";

            AnsiConsole.Clear();
            AnsiConsole.Write(new Panel(new Markup(text))
            {
                Header = new PanelHeader("[bold yellow]SANDBOX SESSION[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(2, 1),
                Expand = false
            });
            UIHelper.Pause();
        }

        private static void DrawSandboxHeader(Hero hero, string message)
        {
            if (message != "")
            {
                AnsiConsole.MarkupLine(message);
                AnsiConsole.WriteLine();
            }

            string text =
                $"[cyan]Hero[/]   [blue]{hero.SafeName}[/] ({hero.GetType().Name})   [cyan]Lv[/] {hero.Level}   [cyan]Stage[/] {hero.CurrentStage}   [cyan]Gold[/] [yellow]{hero.Gold:N0}g[/]   [cyan]Atk[/] {hero.AttackPower}\n" +
                "[yellow]● Temporary hero:[/] [grey]never saved and never counted in player statistics.[/]";

            Panel panel = new Panel(new Markup(text))
            {
                Header = new PanelHeader("[bold yellow]SANDBOX HERO[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
            AnsiConsole.Write(panel);
            AnsiConsole.WriteLine();
        }
    }
}
