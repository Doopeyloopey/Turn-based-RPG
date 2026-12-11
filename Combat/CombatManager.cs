using OOP_final_project.Characters;
using OOP_final_project.Core;
using OOP_final_project.UI;
using Spectre.Console;

namespace OOP_final_project.Combat
{
    // Runs the turn-based battles
    internal class CombatManager
    {
        internal static readonly Random Rng = new Random();

        public static bool RunCombat(Hero p, Enemy en, int st, out int rounds, CombatStats stats)
        {
            rounds = 0;
            p.IsDefending = false;
            Arena arena = Arena.ForStage(st);
            List<string> history = new List<string> { $"A wild {Markup.Escape(en.Name)} blocks your path!" };

            int freezeRolledFor = 0;
            bool frozen = false;

            while (p.Health > 0 && en.Health > 0)
            {
                rounds++;

                if (freezeRolledFor != rounds)
                {
                    frozen = arena.RollFreeze(Rng);
                    freezeRolledFor = rounds;
                }

                StatusEffect skipEffect = p.SkippingEffect;
                bool stunned = skipEffect != null;
                bool arenaFrozen = frozen && !stunned;

                string ac = "0";
                int skill = 0;
                string item = null;

                if (stunned)
                {
                    DrawCombatDashboard(p, en, st, rounds, history, arena, frozen);
                    AnsiConsole.MarkupLine($"\n[bold {skipEffect.Color}]You are {skipEffect.SkipWord}! You lose your action this round.[/]");
                    UIHelper.Pause("Press any key to continue...");
                }
                else if (arenaFrozen)
                {
                    DrawCombatDashboard(p, en, st, rounds, history, arena, frozen);
                    AnsiConsole.MarkupLine($"\n[bold {arena.Color}]You are frozen stiff! You lose your action this round.[/]");
                    UIHelper.Pause("Press any key to continue...");
                }
                else if (!AskPlayerAction(p, en, st, rounds, history, arena, frozen, out ac, out skill, out item))
                {
                    rounds--;
                    continue;
                }

                p.IsDefending = (ac == "4");

                string roundLog = ResolveRound(p, en, ac, skill, item, arena, stats);
                if (p.Health > 0 && en.Health > 0) roundLog += ProcessRoundEnd(p, en, arena, rounds, stats);

                history.Add(roundLog);
                while (history.Count > 2) history.RemoveAt(0);
            }

            en.ClearStatusEffects();
            FillFinalStats(p, rounds, stats);
            return p.Health > 0;
        }

        private static bool AskPlayerAction(Hero p, Enemy en, int st, int round, List<string> history, Arena arena, bool frozen,
                                            out string ac, out int skill, out string item)
        {
            ac = "0";
            skill = 0;
            item = null;

            string itemTag = $"{p.Inventory.Count} items";
            if (p.Inventory.Count == 1) itemTag = "1 item";
            if (p.Inventory.Count == 0) itemTag = "none";

            string[] labels = { "Attack", "Skill", "Item", "Defend" };
            string[] tags = { "", $"{p.Mana} MP", itemTag, "less damage, extra MP" };
            string[] tagColors = { "grey", "blue", "grey", "grey" };
            bool[] disabled = { false, false, p.Inventory.Count == 0, false };

            int startRow = 0;
            while (startRow < disabled.Length - 1 && disabled[startRow]) startRow++;

            int pick = HighlightMenu.Show(
                "TACTICAL ACTION",
                labels,
                tags,
                () => DrawCombatDashboard(p, en, st, round, history, arena, frozen),
                startRow,
                -1,
                tagColors: tagColors,
                disabled: disabled);

            ac = (pick + 1).ToString();

            if (ac == "2")
            {
                skill = PickSkill(p, () => DrawCombatDashboard(p, en, st, round, history, arena, frozen));
                if (skill == 0) return false;
            }
            else if (ac == "3")
            {
                item = PickItem(p, () => DrawCombatDashboard(p, en, st, round, history, arena, frozen));
                if (item == null) return false;
            }
            return true;
        }

        private static string ResolveRound(Hero p, Enemy en, string ac, int skill, string item, Arena arena, CombatStats stats)
        {
            bool playerFirst = p.Speed >= en.Speed;

            string roundLog = "";

            if (playerFirst)
            {
                roundLog += DoPlayerAction(p, en, ac, skill, item, arena, stats);
                if (en.Health > 0)
                {
                    roundLog += "\n > " + DoEnemyTurn(p, en, stats);
                    p.TickBuffs();
                }
            }
            else
            {
                roundLog += DoEnemyTurn(p, en, stats);
                p.TickBuffs();
                if (p.Health > 0) roundLog += "\n > " + DoPlayerAction(p, en, ac, skill, item, arena, stats);
            }
            return roundLog;
        }

        private static string ProcessRoundEnd(Hero p, Enemy en, Arena arena, int rounds, CombatStats stats)
        {
            string log = "";
            int heroBefore = p.Health;
            int foeBefore = en.Health;

            string statusLog = p.ProcessStatusEffects();
            if (statusLog != "") log += "\n > " + statusLog;

            if (p.Health > 0)
            {
                string enemyStatusLog = en.ProcessStatusEffects();
                if (enemyStatusLog != "") log += "\n > " + enemyStatusLog;
            }

            string hazardLog = "";
            if (p.Health > 0 && en.Health > 0) hazardLog = arena.ApplyRoundEndHazard(p, rounds);
            if (hazardLog != "") log += "\n > " + hazardLog;

            stats.DamageTaken += Lost(heroBefore, p.Health);
            stats.DamageDealt += Lost(foeBefore, en.Health);

            if (p.Health > 0 && en.Health > 0)
            {
                string bonusLog = arena.ApplyRoundEndBonus(p, rounds);
                if (bonusLog != "") log += "\n > " + bonusLog;

                int manaGained = p.RegenManaForRound(p.IsDefending);
                if (manaGained > 0) log += "\n > " + $"[blue]{p.SafeName} regains {manaGained} MP.[/]";
            }
            return log;
        }

        private static void FillFinalStats(Hero p, int rounds, CombatStats stats)
        {
            stats.RemainingHealth = p.Health;
            stats.MaxHealth = p.MaxHealth;
            stats.RemainingMana = p.Mana;
            stats.MaxMana = p.MaxMana;
        }

        private static string DoEnemyTurn(Hero p, Enemy en, CombatStats stats)
        {
            int heroBefore = p.Health;
            string log = EnemyTurnLog(p, en, stats);
            stats.DamageTaken += Lost(heroBefore, p.Health);
            return log;
        }

        private static int Lost(int before, int after)
        {
            return Math.Max(0, before - after);
        }

        private static string EnemyTurnLog(Hero p, Enemy en, CombatStats stats)
        {
            string enemySkip = ConsumeSkipLine(en, Markup.Escape(en.Name), "its attack");
            if (enemySkip != null)
            {
                en.IsDefending = false;
                return enemySkip;
            }

            int rawDamage = en.TakeTurn(p);

            if (p.RollDodge(Rng))
            {
                stats.Dodges++;
                return $"{Markup.Escape(en.Name)} attacks, but {p.SafeName} [cyan]DODGES[/] the blow!";
            }

            int taken = p.TakeDamage(rawDamage);
            string log = $"{Markup.Escape(en.LastActionResult)} You took [red]{taken}[/] damage!";
            if (p.Health <= 0) return log;

            string reopened = p.TriggerHitEffects();
            if (reopened != "") log += "\n > " + reopened;

            if (p.Health > 0)
            {
                StatusEffect inflicted = en.RollStatus(Rng, p.IsDefending);
                if (inflicted != null) log += "\n > " + p.AddStatus(inflicted);
            }
            return log;
        }

        private static SkillInfo FindSkill(Hero p, int id)
        {
            foreach (SkillInfo s in p.GetSkillMenu())
            {
                if (s.Id == id) return s;
            }
            return null;
        }

        private static string DoPlayerAction(Hero pl, Enemy en, string ac, int skill, string item, Arena arena, CombatStats stats)
        {
            int enemyBefore = en.Health;
            string log = PlayerActionWithHazards(pl, en, ac, skill, item, arena, stats);
            stats.DamageDealt += Lost(enemyBefore, en.Health);
            return log;
        }

        private static string ConsumeSkipLine(Entity who, string subject, string lostWhat)
        {
            StatusEffect skip = who.SkippingEffect;
            int speedBefore = who.Speed;
            if (!who.ConsumeStun()) return null;

            string line = $"{subject} is [bold {skip.Color}]{skip.SkipWord}[/] and loses {lostWhat}!";
            if (who.Speed < speedBefore) line += $" The cold drains [{skip.Color}]{speedBefore - who.Speed} Speed[/].";
            return line;
        }

        private static string PlayerActionWithHazards(Hero pl, Enemy en, string ac, int skill, string item, Arena arena, CombatStats stats)
        {
            string heroSkip = ConsumeSkipLine(pl, pl.SafeName, "the action");
            if (heroSkip != null) return heroSkip;

            if (ac == "0") return $"[{arena.Color}]{pl.SafeName} is frozen stiff and loses the action![/]";

            if (ac == "2") stats.SkillsUsed++;
            if (ac == "3") stats.ItemsUsed++;

            SkillInfo skillInfo = null;
            if (ac == "2") skillInfo = FindSkill(pl, skill);
            bool isAttack = ac == "1" || (skillInfo != null && skillInfo.IsAttack);

            if (isAttack && arena.RollMiss(Rng))
            {
                if (skillInfo != null) pl.Mana = Math.Max(0, pl.Mana - skillInfo.MpCost);
                return $"{pl.SafeName} swings blindly in the darkness and [grey]MISSES![/]";
            }

            if (isAttack && en.RollDodge(Rng))
            {
                if (skillInfo != null) pl.Mana = Math.Max(0, pl.Mana - skillInfo.MpCost);
                return $"{pl.SafeName} attacks, but {Markup.Escape(en.Name)} [cyan]DODGES[/]!";
            }

            int originalAttack = pl.AttackPower;
            if (isAttack && (arena.FatiguePercent > 0))
                pl.AttackPower = Math.Max(1, (int)(originalAttack * arena.AttackMultiplier));

            try
            {
                return ResolvePlayerAction(pl, en, ac, skill, item, stats);
            }
            finally
            {
                pl.AttackPower = originalAttack;
            }
        }

        private static string ResolvePlayerAction(Hero pl, Enemy en, string ac, int skill, string item, CombatStats stats)
        {
            if (ac == "1")
            {
                double variance = Rng.Next(90, 111) / 100.0;
                int baseDmg = Math.Max(1, (int)(pl.AttackPower * pl.BasicAttackMultiplier * variance));
                bool crit = Rng.Next(1, 101) <= pl.BasicCritChance;
                int raw = baseDmg;
                if (crit)
                {
                    raw = (int)(baseDmg * Hero.CritMultiplier);
                    stats.Crits++;
                }

                int dealt = en.TakeDamage(raw);
                if (crit)
                    return $"{pl.SafeName} landed a [bold yellow]CRITICAL HIT[/] for [green]{dealt}[/] damage!";
                return $"{pl.SafeName} attacked for [green]{dealt}[/] damage!";
            }
            if (ac == "2")
            {
                int critsBefore = pl.TotalCrits;
                pl.ExecuteSkill(en, skill);
                stats.Crits += pl.TotalCrits - critsBefore;
                return pl.LastActionResult;
            }
            if (ac == "3")
            {
                return pl.UseItem(item);
            }
            return $"{pl.SafeName} braces and defends!";
        }

        private static int PickSkill(Hero p, Action drawHeader)
        {
            List<SkillInfo> skills = p.GetSkillMenu();
            string[] headers = { "#", "Skill", "MP", "Power", "Status" };
            bool[] align = { false, false, true, false, false };
            int index = 0;

            while (true)
            {
                List<string[]> rows = new List<string[]>();
                for (int i = 0; i < skills.Count; i++)
                {
                    SkillInfo s = skills[i];
                    string num = (i + 1).ToString();
                    string name = Markup.Escape(s.Name);
                    string cost = $"{s.MpCost} MP";
                    string power = Markup.Escape(s.Power);

                    if (s.MpCost <= p.Mana)
                        rows.Add(new string[] { $"[yellow]{num}[/]", name, cost, power, "[green]Ready[/]" });
                    else
                        rows.Add(new string[] { $"[grey]{num}[/]", $"[grey]{name}[/]", $"[grey]{cost}[/]", $"[grey]{power}[/]", "[red]Not enough MP[/]" });
                }
                rows.Add(new string[] { $"[grey]{skills.Count + 1}[/]", "Cancel", "", "", "" });

                index = MenuUI.ShowTable(
                    $"SELECT SKILL — MP {p.Mana}/{p.MaxMana}",
                    headers, rows, align, drawHeader, null,
                    index, rows.Count - 1);

                if (index >= skills.Count) return 0;

                SkillInfo chosen = skills[index];
                if (chosen.MpCost > p.Mana)
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: Not enough MP for {Markup.Escape(chosen.Name)}. Needs {chosen.MpCost}, you have {p.Mana}.[/]");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }

                return chosen.Id;
            }
        }

        private static string ShortReason(ItemDefinition def)
        {
            if (def.Kind == ItemFactory.KindHealth) return "HP full";
            if (def.Kind == ItemFactory.KindMana) return "MP full";
            return "No status effects";
        }

        public static string PickItem(Hero p)
        {
            return PickItem(p, null);
        }

        public static string PickItem(Hero p, Action drawHeader)
        {
            string[] headers = { "#", "Item", "Effect", "Owned", "Status" };
            bool[] align = { false, false, false, true, false };
            int index = 0;

            while (true)
            {
                List<ItemDefinition> shown = new List<ItemDefinition>();
                int totalOwned = 0;
                foreach (ItemDefinition def in ItemFactory.All)
                {
                    int count = p.CountItem(def.Key);
                    totalOwned += count;
                    if (count > 0 || def.ShopArea <= p.HighestUnlockedArea) shown.Add(def);
                }

                if (totalOwned == 0)
                {
                    AnsiConsole.MarkupLine("\n[red][[Error]]: No items left.[/]");
                    UIHelper.Pause("Press any key to continue...");
                    return null;
                }

                List<string[]> rows = new List<string[]>();
                for (int i = 0; i < shown.Count; i++)
                {
                    ItemDefinition def = shown[i];
                    int owned = p.CountItem(def.Key);
                    string num = (i + 1).ToString();
                    string name = Markup.Escape(def.Name);
                    string effect = Markup.Escape(def.Description);

                    if (owned == 0)
                    {
                        rows.Add(new string[] { $"[grey]{num}[/]", $"[grey]{name}[/]", $"[grey]{effect}[/]", "[grey]0[/]", "[red]None[/]" });
                    }
                    else if (ItemFactory.Create(def.Key).WhyNotUsable(p) != "")
                    {
                        rows.Add(new string[] { $"[grey]{num}[/]", $"[grey]{name}[/]", $"[grey]{effect}[/]", $"[grey]{owned}[/]", $"[grey]{ShortReason(def)}[/]" });
                    }
                    else
                    {
                        rows.Add(new string[] { $"[yellow]{num}[/]", name, effect, owned.ToString(), "[green]Ready[/]" });
                    }
                }
                rows.Add(new string[] { $"[grey]{shown.Count + 1}[/]", "Cancel", "", "", "" });

                index = MenuUI.ShowTable(
                    "USE WHICH ITEM?",
                    headers, rows, align, drawHeader, null,
                    index, rows.Count - 1);

                if (index >= shown.Count) return null;

                ItemDefinition chosen = shown[index];
                if (p.CountItem(chosen.Key) == 0)
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: You have no {Markup.Escape(chosen.Name)}.[/]");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }

                string reason = ItemFactory.Create(chosen.Key).WhyNotUsable(p);
                if (reason != "")
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: {reason}[/]");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }

                return chosen.Key;
            }
        }

        private static void DrawCombatDashboard(Hero pl, Enemy en, int st, int rd, List<string> history, Arena arena, bool frozen)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new Spectre.Console.Rule(Markup.Escape($"STAGE {st} — ROUND {rd}")) { Style = Style.Parse("bold cyan") });
            if (arena != null) AnsiConsole.MarkupLine(arena.InfoLine);
            if (frozen) AnsiConsole.MarkupLine($"[bold {arena.Color}]You are frozen stiff this round! You will lose your action.[/]");

            string buffLine = "";
            if (pl.BuffTurns > 0)
            {
                buffLine = $"\n[cyan]Buff:[/] +{pl.BuffDefense} DEF / +{pl.BuffSpeed} SPD ({pl.BuffTurns} rounds left)";
            }

            string statusLine = "";
            if (pl.StatusEffects.Count > 0)
            {
                List<string> labels = new List<string>();
                foreach (StatusEffect fx in pl.StatusEffects) labels.Add(fx.Label);
                statusLine = "\n[cyan]Status:[/] " + string.Join("  ", labels);
            }

            string playerText =
                $"[green]HP:[/] {UIHelper.Bar(pl.Health, pl.MaxHealth)} {pl.Health}/{pl.MaxHealth}\n" +
                $"[cyan]MP:[/] {UIHelper.Bar(pl.Mana, pl.MaxMana, "blue")} {pl.Mana}/{pl.MaxMana}\n" +
                $"[white]ATK:[/] {pl.AttackPower} | [white]DEF:[/] {pl.DefensePower} | [white]SPD:[/] {pl.Speed}" +
                buffLine +
                statusLine;

            string enemyStatusLine = "";
            if (en.StatusEffects.Count > 0)
            {
                List<string> enemyLabels = new List<string>();
                foreach (StatusEffect enemyFx in en.StatusEffects) enemyLabels.Add(enemyFx.Label);
                enemyStatusLine = "\n[cyan]Status:[/] " + string.Join("  ", enemyLabels);
            }

            string inflictsLine = "";
            if (GameConfig.StatusEffectsEnabled && en.InflictsStatus != "None")
            {
                inflictsLine = "\n[cyan]Inflicts:[/] " + en.DescribeStatus();
            }

            int enemyHp = Math.Max(0, en.Health);
            string enemyText =
                $"[red]HP:[/] {UIHelper.Bar(enemyHp, en.MaxHealth)} {enemyHp}/{en.MaxHealth}\n" +
                $"[white]ATK:[/] {en.AttackPower} | [white]DEF:[/] {en.DefensePower} | [white]SPD:[/] {en.Speed}" +
                inflictsLine +
                enemyStatusLine;

            int fullWidth = Math.Max(HighlightMenu.PanelWidth, AnsiConsole.Profile.Width);
            int gapWidth = fullWidth - 38 - 38;
            Panel heroPanel = new Panel(new Markup(playerText))
            {
                Header = new PanelHeader($"[bold yellow]{pl.SafeName}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse("green"),
                Width = 38
            };
            Panel enemyPanel = new Panel(new Markup(enemyText))
            {
                Header = new PanelHeader($"[bold yellow]{Markup.Escape(en.Name)}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse("red"),
                Width = 38
            };

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn { NoWrap = true, Width = 38, Padding = new Padding(0, 0, 0, 0) });
            grid.AddColumn(new GridColumn { NoWrap = true, Width = gapWidth, Padding = new Padding(0, 0, 0, 0) });
            grid.AddColumn(new GridColumn { NoWrap = true, Width = 38, Padding = new Padding(0, 0, 0, 0) });
            grid.AddRow(heroPanel, new Markup(""), enemyPanel);
            AnsiConsole.Write(grid);

            string logText = "";
            for (int i = 0; i < history.Count; i++)
            {
                if (i > 0) logText += "\n[grey]------[/]\n";
                logText += $"[grey]{history[i]}[/]";
            }
            AnsiConsole.Write(new Panel(new Markup(logText))
            {
                Header = new PanelHeader("[bold yellow]LOG[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = Style.Parse("yellow"),
                Width = fullWidth
            });
        }

        public static Enemy GetEnemyForStage(int globalStage)
        {
            Enemy e = BuildEnemy(globalStage);
            ApplyAreaScale(e, globalStage);
            GameConfig.ApplyDifficulty(e);
            return e;
        }

        private static readonly double[] AreaStatScale = { 1.0, 1.1, 1.3, 1.35, 1.0 };

        private static void ApplyAreaScale(Enemy e, int globalStage)
        {
            int area = ((globalStage - 1) / 20) + 1;
            double scale = AreaStatScale[Math.Min(area, AreaStatScale.Length) - 1];
            if (scale == 1.0) return;
            e.MaxHealth = (int)(e.MaxHealth * scale);
            e.Health = e.MaxHealth;
            e.AttackPower = (int)(e.AttackPower * scale);
        }

        private static Enemy BuildEnemy(int globalStage)
        {
            int area = ((globalStage - 1) / 20) + 1;
            int localStage = ((globalStage - 1) % 20) + 1;

            bool firstType = Rng.Next(0, 2) == 0;

            if (area == 1)
            {
                if (localStage == 10) return new GoblinKingBoss();
                if (localStage == 20) return new OgreKingBoss();
                if (localStage < 10)
                {
                    if (firstType) return new ForestSlime(localStage);
                    return new ForestGoblin(localStage);
                }
                if (firstType) return new ForestOrc(localStage);
                return new ForestOgre(localStage);
            }
            else if (area == 2)
            {
                if (localStage == 10) return new SpiderQueenBoss();
                if (localStage == 20) return new GargoyleLordBoss();
                if (localStage < 10)
                {
                    if (firstType) return new CaveBat(localStage);
                    return new CaveSpider(localStage);
                }
                if (firstType) return new CaveTroll(localStage);
                return new RockGolem(localStage);
            }
            else if (area == 3)
            {
                if (localStage == 10) return new AlphaFrostfangBoss();
                if (localStage == 20) return new FrostGiantMonarchBoss();
                if (localStage < 10)
                {
                    if (firstType) return new TundraWolf(localStage);
                    return new FrostImp(localStage);
                }
                if (firstType) return new IceDrake(localStage);
                return new BlizzardYeti(localStage);
            }
            else if (area == 4)
            {
                if (localStage == 10) return new SandstormLeviathanBoss();
                if (localStage == 20) return new PharaohLichBoss();
                if (localStage < 10)
                {
                    if (firstType) return new SandViper(localStage);
                    return new DuneScorpion(localStage);
                }
                if (firstType) return new TombMummy(localStage);
                return new AnubisWarrior(localStage);
            }
            else
            {
                if (localStage == 10) return new FurnaceBalrogBoss();
                if (localStage >= 20) return new InfernalArchDragonBoss();
                if (localStage < 10)
                {
                    if (firstType) return new CinderImp(localStage);
                    return new MagmaSlime(localStage);
                }
                if (firstType) return new BrimstoneKnight(localStage);
                return new InfernalWyvern(localStage);
            }
        }
    }
}
