using OOP_final_project.Characters;
using OOP_final_project.Combat;
using OOP_final_project.Core;
using OOP_final_project.UI;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.Managers
{
    // Campaign mode flow
    internal static class CampaignManager
    {
        private static int slotNum = 1;

        private const int RestHealthPercent = 25;
        private const int RestManaPercent = 20;
        private const int BossRestHealthPercent = 10;
        private const int BossRestManaPercent = 10;
        private const int DefeatGoldLossPercent = 25;

        public static void RunCampaignMode()
        {
            if (AuthManager.CurrentUser == null || !AuthManager.CurrentUser.HasSaveSlots)
            {
                AnsiConsole.MarkupLine("\n[red][[Error]]: Campaign Mode is for player accounts. Log in as a player to play.[/]");
                UIHelper.Pause();
                return;
            }

            string campaignSub = (TitleScreen.ShowCampaignMenu() + 1).ToString();
            Hero p = null;

            if (campaignSub == "1") p = CreateCharacter();
            else if (campaignSub == "2")
            {
                p = LoadFromSlotMenu(out int loadedSlot);
                if (p != null) slotNum = loadedSlot;
            }

            if (p == null) return;

            p = Promote(p);

            int globalDifficulty = GameConfig.DifficultyIndex;
            GameConfig.DifficultyIndex = p.Difficulty;
            try
            {
                RunCampaign(ref p);
            }
            finally
            {
                GameConfig.DifficultyIndex = globalDifficulty;
            }
        }

        private static Hero LoadFromSlotMenu(out int slot)
        {
            slot = 0;
            int target = SlotMenu.Pick("LOAD GAME — SELECT SLOT");
            if (target == 0) return null;

            AnsiConsole.Clear();
            Hero loaded;
            try
            {
                loaded = FileManager.LoadGame(target, true);
            }
            catch (InvalidSaveFileException ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error]]: {Markup.Escape(ex.Message)}[/]");
                UIHelper.Pause();
                return null;
            }

            if (loaded == null)
            {
                UIHelper.Pause();
                return null;
            }

            slot = target;
            ShowHeroCard(loaded, target, "GAME LOADED", "Saved " + FileManager.GetSlotInfo(target).Saved, "Press any key to continue...");
            return loaded;
        }

        public static int ChooseSaveSlot(string title, int currentSlot)
        {
            return ChooseSaveSlot(title, currentSlot, null);
        }

        public static int ChooseSaveSlot(string title, int currentSlot, Hero hero)
        {
            int slot = SlotMenu.Pick(title, currentSlot);
            if (slot == 0) return 0;

            if (slot != currentSlot && FileManager.SlotHasData(slot))
            {
                if (!ConfirmOverwrite(slot, hero)) return 0;
            }
            return slot;
        }

        private static bool ConfirmOverwrite(int slot, Hero hero)
        {
            SlotInfo old = FileManager.GetSlotInfo(slot);

            string oldText;
            if (old.Corrupted)
                oldText = "[yellow]Corrupted slot[/]\n\n[grey]This save cannot be read.[/]\n" + $"[grey]Saved {Markup.Escape(old.Saved)}[/]";
            else
                oldText = $"[blue]{Markup.Escape(old.Name)}[/] the {Markup.Escape(old.ClassName)}\n" +
                          $"[cyan]Lv[/] {Markup.Escape(old.Level)}   [cyan]Stage[/] {Markup.Escape(old.Stage)}   [cyan]Gold[/] [yellow]{Markup.Escape(old.Gold)}g[/]\n" +
                          $"[grey]Saved {Markup.Escape(old.Saved)}[/]";

            string newText = "[grey]Saving now[/]";
            if (hero != null)
                newText = $"[blue]{hero.SafeName}[/] the {hero.GetType().Name}\n" +
                          $"[cyan]Lv[/] {hero.Level}   [cyan]Stage[/] {hero.CurrentStage}   [cyan]Gold[/] [yellow]{hero.Gold:N0}g[/]\n" +
                          "[grey]Saving now[/]";

            Action drawHeader = () =>
            {
                Panel oldPanel = new Panel(new Markup(oldText))
                {
                    Header = new PanelHeader($"[red]SLOT {slot} (WILL BE ERASED)[/]"),
                    Border = BoxBorder.Rounded,
                    BorderStyle = new Style(Color.Red),
                    Padding = new Padding(1, 0, 1, 0),
                    Width = 38
                };
                Panel newPanel = new Panel(new Markup(newText))
                {
                    Header = new PanelHeader("[green]NEW SAVE[/]"),
                    Border = BoxBorder.Rounded,
                    BorderStyle = new Style(Color.Green),
                    Padding = new Padding(1, 0, 1, 0),
                    Width = 38
                };

                Grid grid = new Grid();
                grid.AddColumn(new GridColumn { NoWrap = true, Width = 38 });
                grid.AddColumn(new GridColumn { NoWrap = true, Width = 38, Padding = new Padding(2, 0, 0, 0) });
                grid.AddRow(oldPanel, newPanel);
                AnsiConsole.Write(grid);
                AnsiConsole.WriteLine();
            };

            string[] labels = { "No, keep the old save", "Yes, overwrite" };
            int pick = HighlightMenu.Show(
                $"OVERWRITE SLOT {slot}?",
                labels,
                null,
                drawHeader,
                0,
                0,
                titleColor: "red",
                borderColor: "red");

            return pick == 1;
        }

        private static readonly string[] DifficultyMenuLabels = { "Normal", "Hard", "Extreme", "Cancel" };
        private static readonly string[] DifficultyTaglines = { "balanced fights", "tougher enemies", "brutal and relentless" };
        private static readonly string[] ClassMenuLabels = { "Warrior", "Mage", "Rogue", "Cancel" };
        private static readonly string[] ClassTaglines = { "tough frontliner", "spell caster", "fast striker" };
        private static readonly string[] ClassPaths = { "Warrior > Knight > Warlord", "Mage > Sorcerer > Wizard", "Rogue > Shadow > Assassin" };

        private static Hero CreateCharacter()
        {
            AnsiConsole.Clear();
            DrawCreationHeader(1, "");
            string nm = AnsiConsole.Prompt(
                new TextPrompt<string>("[yellow]Enter your hero's name[/] [grey](up to 20 characters, Enter = \"Hero\")[/]:")
                    .AllowEmpty());

            nm = (nm ?? "").Replace("[", "").Replace("]", "").Trim();
            if (nm.Length > 20) nm = nm.Substring(0, 20);
            if (string.IsNullOrWhiteSpace(nm)) nm = "Hero";

            int classIndex = SplitMenu.Show("CHOOSE CLASS", ClassMenuLabels, "CLASS PREVIEW", ClassPreview,
                                            () => DrawCreationHeader(2, nm), 0, ClassMenuLabels.Length - 1);

            if (classIndex >= 3)
            {
                AnsiConsole.Clear();
                AnsiConsole.MarkupLine("[yellow]Character creation cancelled.[/]");
                UIHelper.Pause();
                return null;
            }

            Hero p;
            if (classIndex == 0) p = new Warrior(nm);
            else if (classIndex == 1) p = new Mage(nm);
            else p = new Rogue(nm);

            int difficultyIndex = SplitMenu.Show("CHOOSE DIFFICULTY", DifficultyMenuLabels, "DIFFICULTY PREVIEW", DifficultyPreview,
                                                 () => DrawCreationHeader(3, nm), 0, DifficultyMenuLabels.Length - 1);

            if (difficultyIndex >= GameConfig.DifficultyNames.Length)
            {
                AnsiConsole.Clear();
                AnsiConsole.MarkupLine("[yellow]Character creation cancelled.[/]");
                UIHelper.Pause();
                return null;
            }
            p.Difficulty = difficultyIndex;

            int chosenSlot = ChooseSaveSlot("SELECT AUTO-SAVE SLOT", 0, p);
            if (chosenSlot == 0)
            {
                AnsiConsole.MarkupLine("[yellow]Character creation cancelled.[/]");
                UIHelper.Pause();
                return null;
            }

            slotNum = chosenSlot;
            FileManager.SaveGame(p, slotNum, true);
            StatsManager.RecordHero(p);

            ShowHeroCard(p, slotNum);
            return p;
        }

        private static string DifficultyPreview(int i)
        {
            if (i >= GameConfig.DifficultyNames.Length) return "[bold]Cancel[/]\n\n[grey]Go back without creating a hero.[/]";

            double enemyMult = GameConfig.DifficultyMultipliers[i];
            double rewardMult = 1.0 + (enemyMult - 1.0) * 0.5;

            return string.Join("\n", new[]
            {
                $"[bold]{GameConfig.DifficultyNames[i]}[/]  [grey]{DifficultyTaglines[i]}[/]",
                "",
                $"[cyan]Enemy HP & damage[/]  {enemyMult:0.0#}x",
                $"[cyan]Gold & EXP rewards[/] {rewardMult:0.0#}x",
                "",
                "[red]This cannot be changed later.[/]"
            });
        }

        private static void DrawCreationHeader(int step, string heroName)
        {
            AnsiConsole.Write(new Spectre.Console.Rule("[bold cyan]CHARACTER CREATION[/]"));

            string[] steps = { "Name", "Class", "Difficulty", "Save slot" };
            List<string> parts = new List<string>();
            for (int i = 0; i < steps.Length; i++)
            {
                int n = i + 1;
                if (n < step) parts.Add($"[green]\u2714 {steps[i]}[/]");
                else if (n == step) parts.Add($"[bold yellow]\u25BA {steps[i]}[/]");
                else parts.Add($"[grey]  {steps[i]}[/]");
            }
            AnsiConsole.Write(Align.Center(new Markup(string.Join("   ", parts))));

            if (!string.IsNullOrEmpty(heroName))
                AnsiConsole.Write(Align.Center(new Markup($"[grey]Hero:[/] [blue]{Markup.Escape(heroName)}[/]")));
            AnsiConsole.WriteLine();
        }

        private static Hero[] ClassTemplates()
        {
            return new Hero[] { new Warrior("x"), new Mage("x"), new Rogue("x") };
        }

        private static int MaxStat(Hero[] list, Func<Hero, int> stat)
        {
            int best = 1;
            foreach (Hero e in list) best = Math.Max(best, stat(e));
            return best;
        }

        private static string StatBar(string label, int value, int max, string color)
        {
            int filled = Math.Max(1, (int)Math.Round(10.0 * value / max));
            if (filled > 10) filled = 10;
            return $"[bold]{label}[/] [{color}]{new string('\u2588', filled)}[/][grey]{new string('\u2591', 10 - filled)}[/] {value}";
        }

        private static string StatLines(Hero c, Hero[] all)
        {
            return string.Join("\n", new[]
            {
                StatBar("HP ", c.MaxHealth, MaxStat(all, e => e.MaxHealth), "green"),
                StatBar("ATK", c.AttackPower, MaxStat(all, e => e.AttackPower), "red"),
                StatBar("DEF", c.DefensePower, MaxStat(all, e => e.DefensePower), "yellow"),
                StatBar("MP ", c.MaxMana, MaxStat(all, e => e.MaxMana), "blue"),
                StatBar("SPD", c.Speed, MaxStat(all, e => e.Speed), "magenta")
            });
        }

        private static string ClassPreview(int i)
        {
            if (i >= 3) return "[bold]Cancel[/]\n\n[grey]Go back without creating a hero.[/]";

            Hero[] all = ClassTemplates();
            Hero c = all[i];
            string skills = string.Join(", ", c.GetSkillMenu().ConvertAll(s => s.Name));

            return string.Join("\n", new[]
            {
                $"[bold]{ClassMenuLabels[i]}[/]  [grey]{ClassTaglines[i]}[/]",
                $"[grey]Path: {ClassPaths[i]}[/]",
                StatLines(c, all),
                $"[cyan]Skills[/] {skills}"
            });
        }

        private static void ShowHeroCard(Hero p, int slot)
        {
            ShowHeroCard(p, slot, "HERO CREATED", "", "Press any key to enter the campaign hub...");
        }

        private static void ShowHeroCard(Hero p, int slot, string title, string extra, string pauseText)
        {
            Hero[] all = ClassTemplates();

            string levelLine = $"Level {p.Level}  |  Gold {p.Gold:N0}g (+{p.BankGold:N0}g banked)  |  Auto-save: Slot {slot}";
            if (extra != "") levelLine += "  |  " + Markup.Escape(extra);
            string skills = string.Join(", ", p.GetSkillMenu().ConvertAll(s => s.Name));

            string card = string.Join("\n", new[]
            {
                $"[bold blue]{p.SafeName}[/] the [bold]{p.GetType().Name}[/]",
                $"[grey]{levelLine}[/]",
                $"[grey]Difficulty: {GameConfig.DifficultyNames[p.Difficulty]}[/]",
                "",
                StatLines(p, all),
                "",
                $"[cyan]Skills[/] {skills}"
            });

            AnsiConsole.Clear();
            AnsiConsole.Write(Align.Center(new Panel(new Markup(card))
            {
                Header = new PanelHeader($"[bold green]{title}[/]", Justify.Center),
                Border = BoxBorder.Rounded,
                Padding = new Padding(2, 1),
                Expand = false
            }));
            UIHelper.Pause(pauseText);
        }

        // Result of a class advancement
        private class Advancement
        {
            public string From { get; set; }
            public string To { get; set; }
            public int HealthGain { get; set; }
            public int ManaGain { get; set; }
            public int AttackGain { get; set; }
            public int DefenseGain { get; set; }
            public int SpeedGain { get; set; }
            public string NewSkills { get; set; } = "";
        }

        public static Hero Promote(Hero p)
        {
            List<Advancement> log = new List<Advancement>();
            Hero result = Promote(p, log);
            foreach (Advancement a in log) AnsiConsole.Write(BuildAdvancementPanel(a));
            return result;
        }

        private static Hero Promote(Hero p, List<Advancement> log)
        {
            Hero next = p.CreateAdvancedForm();
            if (next == null) return p;
            Hero parent = p.CreateFreshCopy();

            next.Level = p.Level;
            parent.Level = p.Level;
            next.Experience = p.Experience;
            next.Gold = p.Gold;
            next.BankGold = p.BankGold;
            next.WeaponUpgrades = p.WeaponUpgrades;
            next.CurrentStage = p.CurrentStage;
            next.HighestUnlockedArea = p.HighestUnlockedArea;
            next.RestCount = p.RestCount;
            next.ExploreCount = p.ExploreCount;
            next.LastTrackedBlock = p.LastTrackedBlock;
            next.Difficulty = p.Difficulty;
            next.Inventory = p.Inventory;

            Advancement info = new Advancement();
            info.From = parent.GetType().Name;
            info.To = next.GetType().Name;
            info.HealthGain = next.MaxHealth - parent.MaxHealth;
            info.ManaGain = next.MaxMana - parent.MaxMana;
            info.AttackGain = next.AttackPower - parent.AttackPower;
            info.DefenseGain = next.DefensePower - parent.DefensePower;
            info.SpeedGain = next.Speed - parent.Speed;

            List<string> parentSkills = new List<string>();
            foreach (SkillInfo s in parent.GetSkillMenu()) parentSkills.Add(s.Name);
            List<string> newSkills = new List<string>();
            foreach (SkillInfo s in next.GetSkillMenu())
            {
                if (!parentSkills.Contains(s.Name)) newSkills.Add($"{s.Name} ({s.MpCost} MP)");
            }
            info.NewSkills = string.Join(", ", newSkills);
            log.Add(info);

            next.MaxHealth = p.MaxHealth + info.HealthGain; next.Health = next.MaxHealth;
            next.MaxMana = p.MaxMana + info.ManaGain; next.Mana = next.MaxMana;
            next.AttackPower = p.AttackPower + info.AttackGain;
            next.DefensePower = p.DefensePower + info.DefenseGain;
            next.Speed = p.Speed + info.SpeedGain;

            return Promote(next, log);
        }

        public static void PlaySandbox(ref Hero hero)
        {
            int savedSlot = slotNum;
            slotNum = 0;
            SandboxSession.Start();
            try
            {
                RunCampaign(ref hero);
            }
            finally
            {
                SandboxSession.End();
                slotNum = savedSlot;
            }
        }

        private static string SaveNote(string verb)
        {
            if (SandboxSession.Active) return "sandbox: nothing is saved";
            return verb + " to Slot " + slotNum;
        }

        private static void RunCampaign(ref Hero p)
        {
            while (true)
            {
                if (!TownHubManager.RunTownHub(p, ref slotNum)) return;

                p.RestCount = 0;
                p.ExploreCount = 0;

                RunStageLoop(ref p);
                p.ClearStatusEffects();
            }
        }

        private static void RunStageLoop(ref Hero p)
        {
            int bossBannerShownFor = -1;
            int menuIndex = 0;

            while (true)
            {
                if (p.CurrentStage > 100) p.CurrentStage = 81;
                int st = p.CurrentStage;
                int blk = ((st - 1) / 10) + 1;

                if (p.LastTrackedBlock != blk)
                {
                    p.RestCount = 0;
                    p.ExploreCount = 0;
                    p.LastTrackedBlock = blk;
                }

                if (st % 10 == 0 && bossBannerShownFor != st)
                {
                    bossBannerShownFor = st;
                    if (!ShowBossWarning(p, st)) return;
                }

                bool isCheckpoint = (st % 10 == 1);
                bool isBoss = (st % 10 == 0);
                int checkpointStage = ((st - 1) / 10) * 10 + 1;

                string fightTag = "";
                if (isBoss) fightTag = CombatManager.GetEnemyForStage(st).Name;

                string campTag = $"{3 - p.RestCount} left";
                if (isBoss && p.RestCount < 3) campTag += " · weaker";
                if (p.RestCount >= 3) campTag = "none left";

                string exploreTag = $"{2 - p.ExploreCount} left";
                if (isBoss) exploreTag = "boss stage";
                else if (p.ExploreCount >= 2) exploreTag = "none left";

                string itemTag = $"{p.Inventory.Count} items";
                if (p.Inventory.Count == 1) itemTag = "1 item";
                if (p.Inventory.Count == 0) itemTag = "none";

                string returnTag = $"resets to Stage {checkpointStage}";
                string returnColor = "red";
                if (isCheckpoint)
                {
                    returnTag = "checkpoint saved";
                    returnColor = "green";
                }

                string[] stageLabels = { "Fight stage enemy", "Camp / Rest", "Explore route", "Use item", "Back to Town Hub" };
                string[] stageTags = { fightTag, campTag, exploreTag, itemTag, returnTag };
                string[] stageColors = { "red", "grey", "grey", "grey", returnColor };
                bool[] stageOff = { false, p.RestCount >= 3, isBoss || p.ExploreCount >= 2, p.Inventory.Count == 0, false };

                Hero current = p;

                int pick = HighlightMenu.Show(
                    "CHOOSE ACTION",
                    stageLabels,
                    stageTags,
                    () => DrawStageHeader(current, st, isBoss),
                    menuIndex,
                    -1,
                    tagColors: stageColors,
                    disabled: stageOff);

                menuIndex = pick;
                string act = (pick + 1).ToString();

                if (act == "4")
                {
                    UseItemOutsideCombat(p);
                    continue;
                }

                if (act == "5")
                {
                    if (!isCheckpoint)
                    {
                        bool sure = UIHelper.Confirm(
                            "RETURN TO TOWN",
                            $"Returning to town now resets your stage back to Stage {checkpointStage}. Proceed?",
                            "Yes, return to town",
                            "No, stay in the stage",
                            true);

                        if (!sure) continue;

                        p.CurrentStage = ((st - 1) / 10) * 10 + 1;
                    }
                    return;
                }

                if (act == "2")
                {
                    if (p.RestCount < 3)
                    {
                        int hpPercent = isBoss ? BossRestHealthPercent : RestHealthPercent;
                        int mpPercent = isBoss ? BossRestManaPercent : RestManaPercent;
                        int hpBefore = p.Health;
                        int mpBefore = p.Mana;

                        p.RestCount++;
                        p.Health = Math.Min(p.MaxHealth, p.Health + Math.Max(1, p.MaxHealth * hpPercent / 100));
                        p.Mana = Math.Min(p.MaxMana, p.Mana + Math.Max(1, p.MaxMana * mpPercent / 100));
                        ShowCampResult(p, hpBefore, mpBefore, isBoss);
                    }
                    else AnsiConsole.MarkupLine("\n[red][[Error]]: No camp rests left in this block.[/]");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }

                if (act == "3")
                {
                    if (isBoss)
                    {
                        AnsiConsole.MarkupLine("\n[red][[Error]]: You cannot explore on a boss stage.[/]");
                        UIHelper.Pause("Press any key to continue...");
                        continue;
                    }
                    if (!ExploreRoute(ref p, st)) return;
                    continue;
                }

                if (!FightStageEnemy(ref p, st)) return;
            }
        }

        private static bool FightStageEnemy(ref Hero p, int st)
        {
            Enemy en = CombatManager.GetEnemyForStage(st);
            CombatStats stats = new CombatStats();
            bool won = CombatManager.RunCombat(p, en, st, out int rounds, stats);
            p.ClearBuffs();
            p.ClearStatusEffects();
            p.IsDefending = false;

            if (won) return HandleVictory(ref p, en, st, rounds, stats);

            HandleDefeat(p, en, st, rounds, stats);
            return false;
        }

        private static void UseItemOutsideCombat(Hero p)
        {
            string key = CombatManager.PickItem(p);
            if (key == null) return;

            int hpBefore = p.Health;
            int mpBefore = p.Mana;
            string message = p.UseItem(key);

            string name = key;
            foreach (ItemDefinition def in ItemFactory.All)
            {
                if (def.Key == key) name = def.Name;
            }

            string text =
                message + "\n\n" +
                $"[cyan]HP[/]  {UIHelper.Bar(p.Health, p.MaxHealth)}  {hpBefore} → [green]{p.Health}[/] / {p.MaxHealth}   {Change(hpBefore, p.Health)}\n" +
                $"[cyan]MP[/]  {UIHelper.Bar(p.Mana, p.MaxMana, "blue")}  {mpBefore} → [blue]{p.Mana}[/] / {p.MaxMana}   {Change(mpBefore, p.Mana)}\n\n" +
                $"[grey]{Markup.Escape(name)} left: {p.CountItem(key)}[/]";

            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakePanel(text, "[yellow]USE ITEM[/]", Color.Aqua));
            UIHelper.Pause("Press any key to continue...");
        }

        private static string Change(int before, int after)
        {
            if (after == before) return "[grey]no change[/]";
            if (after > before) return $"[green]+{after - before}[/]";
            return $"[red]{after - before}[/]";
        }

        private static bool ExploreRoute(ref Hero p, int st)
        {
            if (p.ExploreCount >= 2)
            {
                AnsiConsole.MarkupLine("\n[red][[Error]]: No explores left in this block.[/]");
                UIHelper.Pause("Press any key to continue...");
                return true;
            }

            ExploreEvent[] routes = { new CautiousPathEvent(), new MarkedTrailEvent(), new ShrineGambleEvent() };

            string[] headers = { "#", "Route", "What you may find", "Risk" };
            List<string[]> rows = new List<string[]>();
            for (int i = 0; i < routes.Length; i++)
            {
                string color = RiskColor(routes[i].Risk);
                rows.Add(new string[] {
                    $"[yellow]{i + 1}[/]",
                    Markup.Escape(routes[i].Title),
                    Markup.Escape(routes[i].Description),
                    $"[{color}]{Markup.Escape(routes[i].Risk)}[/]" });
            }
            rows.Add(new string[] { $"[grey]{routes.Length + 1}[/]", "Cancel", "", "" });

            int pick = MenuUI.ShowTable(
                $"CHOOSE A ROUTE TO EXPLORE   [grey]Explores left: {2 - p.ExploreCount}[/]",
                headers, rows, null, null,
                "[grey]A finished explore counts as clearing the stage. Cancel uses nothing up.[/]",
                0, rows.Count - 1);

            if (pick < 0 || pick >= routes.Length) return true;

            ExploreEvent route = routes[pick];
            p.ExploreCount++;

            int levelBefore = p.Level;
            int hpBefore = p.MaxHealth;
            int mpBefore = p.MaxMana;
            int atkBefore = p.AttackPower;
            int defBefore = p.DefensePower;
            int spdBefore = p.Speed;

            ExploreOutcome outcome = route.Run(p, st);

            if (outcome.AmbushTriggered)
            {
                ShowExploreResult(p, route, outcome, "");
                UIHelper.Pause("Press any key to fight...");
                return FightStageEnemy(ref p, st);
            }

            string levelUpText = "";
            List<Advancement> advancements = new List<Advancement>();
            if (outcome.GainedExp)
            {
                if (p.Level > levelBefore) levelUpText = BuildLevelUpText(p, levelBefore, hpBefore, mpBefore, atkBefore, defBefore, spdBefore, outcome.Notices);
                p = PromoteKeepingStatuses(p, advancements);
                StatsManager.RecordHero(p);
            }

            p.CurrentStage = Math.Min(101, p.CurrentStage + 1);
            SaveKeepingStatuses(p);
            ShowExploreResult(p, route, outcome, $"[cyan]Stage {st} cleared · {SaveNote("auto-saved")}[/]", levelUpText, advancements);
            UIHelper.Pause("Press any key to continue...");
            return true;
        }

        private static void SaveKeepingStatuses(Hero p)
        {
            List<StatusEffect> active = new List<StatusEffect>(p.StatusEffects);
            p.ClearStatusEffects();
            FileManager.SaveGame(p, slotNum, true);
            foreach (StatusEffect effect in active) p.AddStatus(effect);
        }

        private static Hero PromoteKeepingStatuses(Hero p, List<Advancement> log)
        {
            List<StatusEffect> active = new List<StatusEffect>(p.StatusEffects);
            p.ClearStatusEffects();
            Hero next = Promote(p, log);
            foreach (StatusEffect effect in active) next.AddStatus(effect);
            return next;
        }

        private static void DrawStageHeader(Hero p, int st, bool isBoss)
        {
            string left =
                $"[cyan]Hero[/]   [blue]{p.SafeName}[/] the {p.GetType().Name}   [cyan]Lv[/] {p.Level}\n" +
                $"[cyan]HP[/]     {UIHelper.Bar(p.Health, p.MaxHealth)}  {p.Health}/{p.MaxHealth}\n" +
                $"[cyan]MP[/]     {UIHelper.Bar(p.Mana, p.MaxMana, "blue")}  {p.Mana}/{p.MaxMana}\n" +
                $"[cyan]EXP[/]    {UIHelper.Bar(p.Experience, p.ExpToNext, "yellow")}  {p.Experience}/{p.ExpToNext}";

            string right =
                $"[cyan]Gold[/]      [yellow]{p.Gold:N0}g[/] [grey]carried[/] / [yellow]{p.BankGold:N0}g[/] [grey]banked[/]\n" +
                $"[cyan]Rests[/]     {p.RestCount}/3\n" +
                $"[cyan]Explores[/]  {p.ExploreCount}/2\n" +
                $"[cyan]Mode[/]      {GameConfig.DifficultyName}";

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn { NoWrap = true });
            grid.AddColumn(new GridColumn { NoWrap = true, Padding = new Padding(4, 0, 0, 0) });
            grid.AddRow(new Markup(left), new Markup(right));

            List<IRenderable> parts = new List<IRenderable> { grid };

            if (p.StatusEffects.Count > 0)
            {
                List<string> labels = new List<string>();
                foreach (StatusEffect fx in p.StatusEffects) labels.Add(fx.Label);
                parts.Add(new Markup("[cyan]Status[/]   " + string.Join("  ", labels)));
            }
            parts.Add(new Markup(Arena.ForStage(st).InfoLine));

            string title = $"[yellow]STAGE {st} / 100[/]";
            Color border = Color.Aqua;
            if (isBoss)
            {
                title = $"[bold red]STAGE {st} / 100 · BOSS[/]";
                border = Color.Red;
            }

            Panel panel = new Panel(new Rows(parts))
            {
                Header = new PanelHeader(title),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(border),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
            AnsiConsole.Write(panel);
            AnsiConsole.WriteLine();
        }

        private static string RiskColor(string risk)
        {
            if (risk == "Low") return "green";
            if (risk == "Medium") return "yellow";
            if (risk == "High") return "red";
            return "grey";
        }

        private static Panel MakePanel(string text, string headerMarkup, Color border)
        {
            return new Panel(new Markup(text))
            {
                Header = new PanelHeader(headerMarkup),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(border),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
        }

        private static bool ShowBossWarning(Hero p, int st)
        {
            Enemy boss = CombatManager.GetEnemyForStage(st);
            Arena arena = Arena.ForStage(st);
            int checkpoint = ((st - 1) / 10) * 10 + 1;

            string[] labels = { "Face the boss", "Back to Town Hub" };
            string[] tags = { "", $"resets to Stage {checkpoint}" };
            string[] tagColors = { "grey", "red" };

            while (true)
            {
                int pick = HighlightMenu.Show(
                    null,
                    labels,
                    tags,
                    () => DrawBossWarning(p, st, boss, arena),
                    0,
                    -1,
                    tagColors: tagColors);

                if (pick == 0) return true;

                bool sure = UIHelper.Confirm(
                    "RETURN TO TOWN",
                    $"Returning to town now resets your stage back to Stage {checkpoint}. Proceed?",
                    "Yes, return to town",
                    "No, face the boss",
                    true);

                if (sure)
                {
                    p.CurrentStage = checkpoint;
                    return false;
                }
            }
        }

        private static void DrawBossWarning(Hero p, int st, Enemy boss, Arena arena)
        {
            string text =
                $"[bold red]Stage {st} · {Markup.Escape(boss.Name)}[/]\n" +
                $"[cyan]HP[/] {boss.MaxHealth}   [cyan]ATK[/] {boss.AttackPower}   [cyan]DEF[/] {boss.DefensePower}   [cyan]SPD[/] {boss.Speed}\n" +
                $"[cyan]Arena[/] {arena.AreaName} [grey]({Markup.Escape(arena.ShortLabel)})[/]";

            if (GameConfig.StatusEffectsEnabled && boss.InflictsStatus != "None")
                text += "\n[cyan]Inflicts[/] " + boss.DescribeStatus();

            if (p.Health * 100 < p.MaxHealth * 60)
            {
                int pct = (int)Math.Round(100.0 * p.Health / p.MaxHealth);
                text += $"\n\n[yellow]Your HP is {pct}%. You can still Camp or use an item before the fight.[/]";
            }

            FigletText banner = new FigletText("BOSS") { Color = Color.Red, Justification = Justify.Center };

            Panel panel = new Panel(new Rows(banner, new Markup(text)))
            {
                Header = new PanelHeader("[bold red]*** BOSS STAGE AHEAD ***[/]"),
                Border = BoxBorder.Heavy,
                BorderStyle = new Style(Color.Red),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
            AnsiConsole.Write(panel);
            AnsiConsole.WriteLine();
        }

        private static void ShowCampResult(Hero p, int hpBefore, int mpBefore, bool isBoss)
        {
            string text =
                $"[cyan]HP[/]  {UIHelper.Bar(p.Health, p.MaxHealth)}  {hpBefore} → [green]{p.Health}[/] / {p.MaxHealth}   [green]+{p.Health - hpBefore}[/]\n" +
                $"[cyan]MP[/]  {UIHelper.Bar(p.Mana, p.MaxMana, "blue")}  {mpBefore} → [blue]{p.Mana}[/] / {p.MaxMana}   [blue]+{p.Mana - mpBefore}[/]\n" +
                $"[grey]Rests left in this block: {3 - p.RestCount}[/]";
            if (isBoss) text += "\n[grey]The boss is too close to rest well.[/]";

            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakePanel(text, "[yellow]CAMP[/]", Color.Aqua));
        }

        private static void ShowExploreResult(Hero p, ExploreEvent route, ExploreOutcome outcome, string clearedLine)
        {
            ShowExploreResult(p, route, outcome, clearedLine, "", new List<Advancement>());
        }

        private static void ShowExploreResult(Hero p, ExploreEvent route, ExploreOutcome outcome, string clearedLine, string levelUpText, List<Advancement> advancements)
        {
            string text =
                $"[bold]{Markup.Escape(route.Title)}[/]\n" +
                outcome.Message + "\n\n" +
                $"[grey]Explores left in this block: {2 - p.ExploreCount}[/]";
            if (clearedLine != "") text += "\n" + clearedLine;

            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakePanel(text, "[yellow]EXPLORE[/]", Color.Aqua));

            if (levelUpText != "") AnsiConsole.Write(MakePanel(levelUpText, "[bold yellow]★ LEVEL UP ★[/]", Color.Yellow));
            foreach (Advancement a in advancements) AnsiConsole.Write(BuildAdvancementPanel(a));
        }

        private static Panel BuildAdvancementPanel(Advancement a)
        {
            List<string> gains = new List<string>();
            if (a.HealthGain != 0) gains.Add($"+{a.HealthGain} Max HP");
            if (a.ManaGain != 0) gains.Add($"+{a.ManaGain} Max MP");
            if (a.AttackGain != 0) gains.Add($"+{a.AttackGain} Attack");
            if (a.DefenseGain != 0) gains.Add($"+{a.DefenseGain} Defense");
            if (a.SpeedGain != 0) gains.Add($"+{a.SpeedGain} Speed");

            string text = $"[bold white]{a.From}[/] [grey]→[/] [bold magenta]{a.To}[/]";
            if (gains.Count > 0) text += "\n[green]" + string.Join("   ", gains) + "[/]";
            if (a.NewSkills != "") text += "\n[cyan]New skills:[/] " + Markup.Escape(a.NewSkills);

            return MakePanel(text, "[magenta]CLASS ADVANCEMENT[/]", Color.Fuchsia);
        }

        private static string BuildLevelUpText(Hero p, int levelBefore, int hpBefore, int mpBefore, int atkBefore, int defBefore, int spdBefore, List<string> unlocks)
        {
            string title = $"[bold white]{p.SafeName} reached Level {p.Level}[/]";
            if (p.Level - levelBefore > 1) title += $" [grey](+{p.Level - levelBefore} levels)[/]";

            string text = title + "\n\n" +
                $"[cyan]Max HP[/]   {hpBefore} → [green]{p.MaxHealth}[/]     [cyan]Max MP[/]   {mpBefore} → [green]{p.MaxMana}[/]\n" +
                $"[cyan]Attack[/]   {atkBefore} → [green]{p.AttackPower}[/]     [cyan]Defense[/]  {defBefore} → [green]{p.DefensePower}[/]     [cyan]Speed[/] {spdBefore} → [green]{p.Speed}[/]";

            foreach (string unlock in unlocks) text += "\n[green]" + Markup.Escape(unlock) + "[/]";
            return text;
        }

        private static void DrawVictory(Hero p, Enemy en, int st, int rounds, CombatStats stats, string levelUpText, List<Advancement> advancements, List<string> events)
        {
            string text =
                $"[cyan]Cleared[/]   Stage {st} · [darkmagenta]{Markup.Escape(en.Name)}[/] [grey]({rounds} rounds)[/]\n" +
                $"[cyan]EXP[/]       [cyan]+{en.ExpReward}[/]   {UIHelper.Bar(p.Experience, p.ExpToNext, "yellow")}  {p.Experience}/{p.ExpToNext}\n" +
                $"[cyan]Gold[/]      [yellow]+{en.GoldReward:N0}g[/]  [grey](total {p.Gold:N0}g)[/]\n\n" +
                "[grey]Battle report[/]\n" +
                $"[cyan]Damage[/]    [green]{stats.DamageDealt}[/] dealt / [red]{stats.DamageTaken}[/] taken\n" +
                $"[cyan]Used[/]      {stats.SkillsUsed} skills, {stats.ItemsUsed} items\n" +
                $"[cyan]Crits[/]     [yellow]{stats.Crits}[/]   [cyan]Dodges[/] [cyan]{stats.Dodges}[/]\n" +
                $"[cyan]After[/]     HP {stats.RemainingHealth}/{stats.MaxHealth} | MP {stats.RemainingMana}/{stats.MaxMana}";

            if (events.Count > 0) text += "\n\n" + string.Join("\n", events);

            AnsiConsole.Write(MakePanel(text, "[bold green]VICTORY[/]", Color.Green));

            if (levelUpText != "") AnsiConsole.Write(MakePanel(levelUpText, "[bold yellow]★ LEVEL UP ★[/]", Color.Yellow));
            foreach (Advancement a in advancements) AnsiConsole.Write(BuildAdvancementPanel(a));
        }

        private static bool HandleVictory(ref Hero p, Enemy en, int st, int rounds, CombatStats stats)
        {
            p.Gold += en.GoldReward;

            int levelBefore = p.Level;
            int hpBefore = p.MaxHealth;
            int mpBefore = p.MaxMana;
            int atkBefore = p.AttackPower;
            int defBefore = p.DefensePower;
            int spdBefore = p.Speed;

            List<string> unlocks = new List<string>();
            p.GainExperience(en.ExpReward, unlocks);

            string levelUpText = "";
            if (p.Level > levelBefore) levelUpText = BuildLevelUpText(p, levelBefore, hpBefore, mpBefore, atkBefore, defBefore, spdBefore, unlocks);

            List<Advancement> advancements = new List<Advancement>();
            p = Promote(p, advancements);
            StatsManager.RecordBattle(p, true, rounds, st);

            FileManager.LogBattleResult(p.Name, rounds, $"Defeated {en.Name} on Stage {st} | {stats.ToLogText()}");

            p.CurrentStage = Math.Min(101, p.CurrentStage + 1);
            int nxt = p.CurrentStage;

            Hero shown = p;
            List<string> events = new List<string>();

            if (nxt > 100)
            {
                events.Add("[bold green]*** CAMPAIGN COMPLETED! ***[/]");
                p.CurrentStage = 81;
                FileManager.SaveGame(p, slotNum, true);
                events.Add($"[grey]{SaveNote("Saved")}[/]");

                AnsiConsole.Clear();
                DrawVictory(shown, en, st, rounds, stats, levelUpText, advancements, events);
                UIHelper.Pause();
                return false;
            }

            int unlockedArea = 0;
            if (nxt == 21) unlockedArea = 2;
            else if (nxt == 41) unlockedArea = 3;
            else if (nxt == 61) unlockedArea = 4;
            else if (nxt == 81) unlockedArea = 5;

            if (unlockedArea > 0 && p.HighestUnlockedArea < unlockedArea)
            {
                p.HighestUnlockedArea = unlockedArea;
                events.Add($"[yellow]★ Area {unlockedArea} unlocked[/]");
            }

            bool checkpoint = ((nxt - 1) % 10 == 0);
            if (checkpoint) events.Add($"[yellow]★ Checkpoint reached: Stage {nxt - 1} boss defeated[/]");

            FileManager.SaveGame(p, slotNum, true);
            events.Add($"[grey]{SaveNote("Auto-saved")}[/]");

            if (checkpoint)
            {
                string[] labels = { $"Continue to Stage {nxt}", "Back to Town Hub" };
                int pick = HighlightMenu.Show(
                    null,
                    labels,
                    null,
                    () => DrawVictory(shown, en, st, rounds, stats, levelUpText, advancements, events),
                    0,
                    -1);
                return pick == 0;
            }

            AnsiConsole.Clear();
            DrawVictory(shown, en, st, rounds, stats, levelUpText, advancements, events);
            UIHelper.Pause("Press any key to advance...");
            return true;
        }

        private static void HandleDefeat(Hero p, Enemy en, int st, int rounds, CombatStats stats)
        {
            FileManager.LogBattleResult(en.Name, rounds, $"Defeated {p.Name} on Stage {st} | {stats.ToLogText()}");
            StatsManager.RecordBattle(p, false, rounds, st);

            int checkpoint = ((st - 1) / 10) * 10 + 1;
            p.CurrentStage = checkpoint;

            int goldLost = p.Gold * DefeatGoldLossPercent / 100;
            p.Gold -= goldLost;

            p.Health = p.MaxHealth;
            p.Mana = p.MaxMana;
            FileManager.SaveGame(p, slotNum, true);

            string text =
                $"[red]{p.SafeName} fell on Stage {st}[/] to [darkmagenta]{Markup.Escape(en.Name)}[/] [grey]({rounds} rounds)[/]\n\n" +
                $"[cyan]Returned to[/]   Stage {checkpoint} [grey](last checkpoint)[/]\n" +
                "[cyan]HP / MP[/]       [green]fully restored[/]\n" +
                $"[cyan]Gold lost[/]     [red]-{goldLost:N0}g[/] [grey]({DefeatGoldLossPercent}% of carried gold, {p.Gold:N0}g left)[/]\n" +
                $"[cyan]Banked gold[/]   [green]safe[/] [grey]({p.BankGold:N0}g)[/]\n" +
                $"[cyan]Level[/]         [green]kept[/] [grey](Lv {p.Level})[/]\n" +
                $"[cyan]Damage[/]        [green]{stats.DamageDealt}[/] dealt / [red]{stats.DamageTaken}[/] taken\n\n" +
                $"[grey]{SaveNote("Saved")}[/]";

            AnsiConsole.Clear();
            AnsiConsole.Write(MakePanel(text, "[bold red]DEFEAT[/]", Color.Red));
            UIHelper.Pause("Press any key to return to town...");
        }
    }
}
