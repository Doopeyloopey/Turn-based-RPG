using OOP_final_project.Characters;
using OOP_final_project.Combat;
using OOP_final_project.Core;
using OOP_final_project.UI;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace OOP_final_project.Managers
{
    // Town menu and services
    internal class TownHubManager
    {
        private static readonly string[] AreaNames = { "Forest", "Caves", "Tundra", "Desert", "Volcanic" };
        private static readonly string[] AreaBosses = { "Ogre King", "Gargoyle Lord", "Frost Giant Monarch", "Pharaoh Lich", "Infernal Arch-Dragon" };

        private static int AreaOf(int stage)
        {
            int area = ((stage - 1) / 20) + 1;
            if (area < 1) area = 1;
            if (area > 5) area = 5;
            return area;
        }

        public static bool RunTownHub(Hero p, ref int slotNum)
        {
            int menuIndex = 0;

            while (true)
            {
                int upgradeCap = AreaOf(p.CurrentStage) * 3;
                int innCost = TavernBaseCost + (p.Level * TavernCostPerLevel);
                bool needsRest = p.Health < p.MaxHealth || p.Mana < p.MaxMana;

                string innTag = "-";
                string innColor = "grey";
                if (needsRest)
                {
                    innTag = $"{innCost:N0}g";
                    if (p.Gold >= innCost) innColor = "yellow";
                    else innColor = "red";
                }

                string itemTag = $"{p.Inventory.Count} items";
                if (p.Inventory.Count == 1) itemTag = "1 item";
                if (p.Inventory.Count == 0) itemTag = "none";

                string slotTag = "No slot";
                if (slotNum >= 1) slotTag = $"Slot {slotNum}";
                if (SandboxSession.Active) slotTag = "Sandbox";

                string leaveLabel = "Back to main menu";
                if (SandboxSession.Active) leaveLabel = "Back to Sandbox";

                string[] labels = {
                    "Select area and stage",
                    "Antoinette (buy potions)",
                    "Jules (enhance weapon)",
                    "The Banker (store gold)",
                    "The Inn (rest to full)",
                    "Save game",
                    leaveLabel
                };
                string[] tags = {
                    $"Stage {p.CurrentStage}",
                    itemTag,
                    $"{p.WeaponUpgrades}/{upgradeCap} used",
                    $"{p.BankGold:N0}g stored",
                    innTag,
                    slotTag,
                    ""
                };
                string[] tagColors = { "grey", "grey", "grey", "grey", innColor, "grey", "grey" };

                menuIndex = HighlightMenu.Show(
                    "TOWN HUB",
                    labels,
                    tags,
                    () => DrawHubHeader(p),
                    menuIndex,
                    -1,
                    tagColors: tagColors);

                if (menuIndex == 0) { if (SelectAreaAndStage(p)) return true; }
                else if (menuIndex == 1) RunShop(p);
                else if (menuIndex == 2) RunBlacksmith(p);
                else if (menuIndex == 3) RunBank(p);
                else if (menuIndex == 4) RunTavern(p);
                else if (menuIndex == 5) ManualSave(p, ref slotNum);
                else if (menuIndex == 6) return false;
            }
        }

        private static void DrawHubHeader(Hero p)
        {
            int area = AreaOf(p.CurrentStage);

            string left =
                $"[cyan]Hero[/]   [blue]{p.SafeName}[/] the {p.GetType().Name}   [cyan]Lv[/] {p.Level}\n" +
                $"[cyan]HP[/]     {UIHelper.Bar(p.Health, p.MaxHealth)}  {p.Health}/{p.MaxHealth}\n" +
                $"[cyan]MP[/]     {UIHelper.Bar(p.Mana, p.MaxMana, "blue")}  {p.Mana}/{p.MaxMana}\n" +
                $"[cyan]EXP[/]    {UIHelper.Bar(p.Experience, p.ExpToNext, "yellow")}  {p.Experience}/{p.ExpToNext}";

            string right =
                $"[cyan]Gold[/]   [yellow]{p.Gold:N0}g[/] [grey]carried[/] / [yellow]{p.BankGold:N0}g[/] [grey]banked[/]\n" +
                $"[cyan]Stage[/]  {p.CurrentStage} · {AreaNames[area - 1]}\n" +
                $"[cyan]Areas[/]  {p.HighestUnlockedArea}/5 unlocked\n" +
                $"[cyan]Mode[/]   {GameConfig.DifficultyNames[p.Difficulty]}";

            Grid grid = new Grid();
            grid.AddColumn(new GridColumn { NoWrap = true });
            grid.AddColumn(new GridColumn { NoWrap = true, Padding = new Padding(4, 0, 0, 0) });
            grid.AddRow(new Markup(left), new Markup(right));

            IRenderable content = grid;

            if (p.Health * 100 < p.MaxHealth * 60)
            {
                int innCost = TavernBaseCost + (p.Level * TavernCostPerLevel);
                content = new Rows(grid, new Markup($"[red]HP is low. A bed at the Inn costs {innCost:N0}g.[/]"));
            }

            Panel panel = new Panel(content)
            {
                Header = new PanelHeader("[bold yellow]HERO[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
            AnsiConsole.Write(panel);
            AnsiConsole.WriteLine();
        }

        private static bool SelectAreaAndStage(Hero p)
        {
            string[] headers = { "#", "Area", "Stages", "Boss", "Hazard", "Status" };
            List<string[]> rows = new List<string[]>();

            for (int i = 0; i < AreaNames.Length; i++)
            {
                int areaNumber = i + 1;
                string stages = $"{(i * 20) + 1} - {(i + 1) * 20}";
                string hazard = Markup.Escape(Arena.ForArea(areaNumber).ShortLabel);

                if (areaNumber > p.HighestUnlockedArea)
                {
                    rows.Add(new string[] { $"[grey]{areaNumber}[/]", $"[grey]{AreaNames[i]}[/]", $"[grey]{stages}[/]", $"[grey]{AreaBosses[i]}[/]", $"[grey]{hazard}[/]", "[red]LOCKED[/]" });
                }
                else
                {
                    string status = "[yellow]UNLOCKED[/]";
                    if (p.HighestUnlockedArea > areaNumber) status = "[green]CLEARED[/]";
                    rows.Add(new string[] { $"[yellow]{areaNumber}[/]", AreaNames[i], stages, AreaBosses[i], hazard, status });
                }
            }
            rows.Add(new string[] { $"[grey]{AreaNames.Length + 1}[/]", "Back", "", "", "", "" });

            int backRow = rows.Count - 1;
            int index = Math.Min(p.HighestUnlockedArea, AreaNames.Length) - 1;
            int selectedArea = 0;

            while (selectedArea == 0)
            {
                index = MenuUI.ShowTable(
                    "SELECT CAMPAIGN AREA",
                    headers, rows, null, null,
                    "[grey]Grey = locked (defeat the previous Area Boss to unlock it)[/]",
                    index, backRow);

                if (index == backRow) return false;

                if (index + 1 > p.HighestUnlockedArea)
                {
                    AnsiConsole.MarkupLine("\n[red][[Locked]]: Defeat the previous Area Boss to unlock this area![/]");
                    UIHelper.Pause("Press any key to continue...");
                }
                else selectedArea = index + 1;
            }

            int baseStage = ((selectedArea - 1) * 20) + 1;
            int midBossCheckpoint = baseStage + 10;

            if (p.HighestUnlockedArea > selectedArea)
            {
                string[] entryLabels = { "First stage of the area", "Post-midboss", "Cancel" };
                string[] entryTags = { $"Stage {baseStage}", $"Stage {midBossCheckpoint}", "" };
                string[] entryColors = { "yellow", "yellow", "grey" };

                int pick = HighlightMenu.Show(
                    $"AREA {selectedArea} COMPLETED",
                    entryLabels,
                    entryTags,
                    null,
                    0,
                    2,
                    tagColors: entryColors,
                    subtitle: "Select starting entry point");

                if (pick == 2) return false;
                if (pick == 1) p.CurrentStage = midBossCheckpoint;
                else p.CurrentStage = baseStage;
            }
            else
            {
                int curProg = p.CurrentStage;
                int cp = ((curProg - 1) / 10) * 10 + 1;

                if (curProg > baseStage && cp > baseStage && curProg <= selectedArea * 20)
                {
                    bool resume = UIHelper.Confirm(
                        "CHECKPOINT FOUND",
                        $"Resume from Stage {cp}?",
                        "Yes, resume checkpoint",
                        $"No, restart the area (Stage {baseStage})",
                        false);

                    if (resume) p.CurrentStage = cp;
                    else p.CurrentStage = baseStage;
                }
                else p.CurrentStage = baseStage;
            }

            return true;
        }

        private static void RunShop(Hero p)
        {
            string[] headers = { "#", "Item", "Effect", "Price", "Owned" };
            bool[] align = { false, false, false, true, true };
            int index = 0;

            while (true)
            {
                List<ItemDefinition> forSale = new List<ItemDefinition>();
                foreach (ItemDefinition def in ItemFactory.All)
                {
                    if (def.ShopArea <= p.HighestUnlockedArea) forSale.Add(def);
                }

                List<string[]> rows = new List<string[]>();
                for (int i = 0; i < forSale.Count; i++)
                {
                    ItemDefinition entry = forSale[i];
                    int owned = p.CountItem(entry.Key);

                    string price = $"[red]{entry.Price:N0}g[/]";
                    if (p.Gold >= entry.Price) price = $"[yellow]{entry.Price:N0}g[/]";

                    string ownedText = $"{owned}/{ItemFactory.CarryLimit}";
                    if (owned >= ItemFactory.CarryLimit) ownedText = $"[grey]{ownedText}[/]";

                    rows.Add(new string[] { $"[yellow]{i + 1}[/]", entry.Name, entry.Description, price, ownedText });
                }
                rows.Add(new string[] { $"[yellow]{forSale.Count + 1}[/]", "Back", "", "", "" });
                int exitRow = rows.Count - 1;

                index = MenuUI.ShowTable(
                    $"ANTOINETTE'S POTION SHOP — Gold: {p.Gold:N0}g",
                    headers, rows, align,
                    () => DrawStatusLines(p),
                    null,
                    index, exitRow);

                if (index == exitRow) return;

                ItemDefinition wanted = forSale[index];

                int room = ItemFactory.CarryLimit - p.CountItem(wanted.Key);
                int affordable = ItemFactory.CarryLimit;
                if (wanted.Price > 0) affordable = p.Gold / wanted.Price;
                int max = Math.Min(room, affordable);

                if (room <= 0)
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: You cannot carry more than {ItemFactory.CarryLimit} {Markup.Escape(wanted.Name)}s.[/]");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }
                if (max <= 0)
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: You cannot afford any right now ({wanted.Price:N0}g each, you have {p.Gold:N0}g).[/]{BankHint(p)}");
                    UIHelper.Pause("Press any key to continue...");
                    continue;
                }

                int quantity = PickQuantity(p, wanted, max);
                if (quantity == 0) continue;

                int goldBefore = p.Gold;
                int ownedBefore = p.CountItem(wanted.Key);

                int bought = 0;
                for (int n = 0; n < quantity; n++)
                {
                    if (p.AddItem(wanted.Key))
                    {
                        p.Gold -= wanted.Price;
                        bought++;
                    }
                }

                string purchaseText =
                    $"[bold]{bought} × {Markup.Escape(wanted.Name)}[/]\n\n" +
                    $"[cyan]Spent[/]   [yellow]{bought * wanted.Price:N0}g[/]   [cyan]Gold[/]  {goldBefore:N0}g → [yellow]{p.Gold:N0}g[/]\n" +
                    $"[cyan]Owned[/]   {ownedBefore} → [green]{p.CountItem(wanted.Key)}[/] [grey]/ {ItemFactory.CarryLimit}[/]";

                AnsiConsole.WriteLine();
                AnsiConsole.Write(MakeCard(purchaseText, "[yellow]PURCHASE[/]", Color.Aqua));
                UIHelper.Pause("Press any key to continue...");
            }
        }

        private static int PickQuantity(Hero p, ItemDefinition item, int max)
        {
            int quantity = 1;
            int result = 0;

            AnsiConsole.Clear();
            DrawStatusLines(p);

            AnsiConsole.Live(BuildQuantityView(p, item, quantity, max))
                .AutoClear(false)
                .Start(ctx =>
                {
                    ctx.Refresh();

                    while (true)
                    {
                        int before = quantity;

                        do
                        {
                            ConsoleKeyInfo key = Console.ReadKey(true);

                            if (key.Key == ConsoleKey.LeftArrow)
                            {
                                if (quantity > 1) quantity--;
                            }
                            else if (key.Key == ConsoleKey.RightArrow)
                            {
                                if (quantity < max) quantity++;
                            }
                            else if (key.Key >= ConsoleKey.D1 && key.Key <= ConsoleKey.D9)
                            {
                                quantity = Math.Min(max, key.Key - ConsoleKey.D1 + 1);
                            }
                            else if (key.Key == ConsoleKey.D0)
                            {
                                quantity = Math.Min(max, 10);
                            }
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                result = quantity;
                                return;
                            }
                            else if (key.Key == ConsoleKey.Escape)
                            {
                                result = 0;
                                return;
                            }
                        }
                        while (Console.KeyAvailable);

                        if (quantity != before)
                        {
                            ctx.UpdateTarget(BuildQuantityView(p, item, quantity, max));
                            ctx.Refresh();
                        }
                    }
                });

            return result;
        }

        private static IRenderable BuildQuantityView(Hero p, ItemDefinition item, int quantity, int max)
        {
            int owned = p.CountItem(item.Key);
            int total = item.Price * quantity;

            string note = $"(max {max})";
            if (quantity == max)
            {
                int room = ItemFactory.CarryLimit - owned;
                if (max == room) note = $"(max {max}: carry limit)";
                else note = $"(max {max}: all your gold)";
            }

            string text =
                $"[grey]{Markup.Escape(item.Description)} each[/]\n\n" +
                $"[cyan]Price[/]      [yellow]{item.Price:N0}g[/] each          [cyan]You own[/]  {owned}/{ItemFactory.CarryLimit}\n" +
                $"[cyan]Quantity[/]   [yellow]◄[/]  [bold white]{quantity}[/]  [yellow]►[/]   [grey]{note}[/]\n\n" +
                $"[cyan]Total[/]      [yellow]{total:N0}g[/]   [grey]→ {p.Gold - total:N0}g left[/]";

            Panel panel = new Panel(new Markup(text))
            {
                Header = new PanelHeader($"[bold yellow]BUY {Markup.Escape(item.Name.ToUpper())}[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = 64
            };

            return new Rows(panel, new Markup("\n[grey]Left/Right: change   1-9: set   Enter: buy   Esc: cancel[/]"));
        }

        private const int TavernBaseCost = 10;
        private const int TavernCostPerLevel = 2;

        private static void RunTavern(Hero p)
        {
            string[] headers = { "#", "Service", "Effect", "Price" };
            bool[] align = { false, false, false, true };
            int index = 0;

            while (true)
            {
                int cost = TavernBaseCost + (p.Level * TavernCostPerLevel);
                bool needsRest = p.Health < p.MaxHealth || p.Mana < p.MaxMana;

                string price;
                if (!needsRest) price = "[grey]-[/]";
                else if (p.Gold >= cost) price = $"[yellow]{cost:N0}g[/]";
                else price = $"[red]{cost:N0}g[/]";

                List<string[]> rows = new List<string[]>
                {
                    new string[] { "[yellow]1[/]", "Rest in a bed", "Restores full HP and MP", price },
                    new string[] { "[yellow]2[/]", "Back", "", "" }
                };

                index = MenuUI.ShowTable(
                    $"THE SLEEPING DRAGON INN — Gold: {p.Gold:N0}g",
                    headers, rows, align,
                    () => DrawStatusLines(p),
                    null,
                    index, 1);

                if (index == 1) return;

                if (!needsRest)
                {
                    AnsiConsole.MarkupLine("\n[yellow]You are already fully rested. The innkeeper tells you to save your coins.[/]");
                }
                else if (p.Gold < cost)
                {
                    AnsiConsole.MarkupLine($"\n[red][[Error]]: Not enough gold. A bed costs {cost:N0}g and you have {p.Gold:N0}g.[/]{BankHint(p)}");
                }
                else
                {
                    p.Gold -= cost;
                    int hpBefore = p.Health;
                    int mpBefore = p.Mana;
                    p.Health = p.MaxHealth;
                    p.Mana = p.MaxMana;

                    string restText =
                        "[green]You sleep soundly and wake up fully restored.[/]\n\n" +
                        $"[cyan]HP[/]  {UIHelper.Bar(p.Health, p.MaxHealth)}  {hpBefore} → [green]{p.Health}[/] / {p.MaxHealth}   {Change(hpBefore, p.Health)}\n" +
                        $"[cyan]MP[/]  {UIHelper.Bar(p.Mana, p.MaxMana, "blue")}  {mpBefore} → [blue]{p.Mana}[/] / {p.MaxMana}   {Change(mpBefore, p.Mana)}\n\n" +
                        $"[cyan]Price[/]  [yellow]{cost:N0}g[/]   [cyan]Gold left[/]  [yellow]{p.Gold:N0}g[/]";

                    AnsiConsole.WriteLine();
                    AnsiConsole.Write(MakeCard(restText, "[yellow]THE SLEEPING DRAGON INN[/]", Color.Aqua));
                }
                UIHelper.Pause("Press any key to continue...");
            }
        }

        private const int WithdrawFeePercent = 5;

        private static string BankHint(Hero p)
        {
            if (p.BankGold <= 0) return "";
            return $" [grey]({p.BankGold:N0}g is in the bank. Withdraw it at the Banker.)[/]";
        }

        private static int WithdrawFee(int amount)
        {
            return Math.Max(1, (amount * WithdrawFeePercent + 99) / 100);
        }

        private static void RunBank(Hero p)
        {
            int index = 0;
            string[] labels = { "Deposit gold", "Withdraw gold", "Back" };

            while (true)
            {
                string[] tags = { $"{p.Gold:N0}g carried", $"{p.BankGold:N0}g banked ({WithdrawFeePercent}% fee)", "" };

                index = HighlightMenu.Show(
                    "THE BANKER",
                    labels,
                    tags,
                    () => DrawBankHeader(p),
                    index,
                    2,
                    null);

                if (index == 2) return;

                if (index == 0) Deposit(p);
                else Withdraw(p);
            }
        }

        private static void DrawBankHeader(Hero p)
        {
            string text =
                $"[cyan]Carried[/]   [yellow]{p.Gold:N0}g[/]\n" +
                $"[cyan]Banked[/]    [yellow]{p.BankGold:N0}g[/]\n\n" +
                $"[grey]Depositing is free. Withdrawing costs {WithdrawFeePercent}% (at least 1g).[/]\n" +
                "[grey]Shops, the Inn and the forge only take carried gold.[/]";
            AnsiConsole.Write(MakeCard(text, "[yellow]BANK[/]", Color.Aqua));
            AnsiConsole.WriteLine();
        }

        private static int AskAmount(string question, int max)
        {
            AnsiConsole.WriteLine();
            int amount = AnsiConsole.Prompt(
                new TextPrompt<int>($"{question} [grey](0 = cancel, Enter = {max:N0})[/]")
                    .DefaultValue(max)
                    .Validate(n =>
                    {
                        if (n >= 0) return ValidationResult.Success();
                        return ValidationResult.Error("[red]Enter 0 or more.[/]");
                    }));

            return Math.Min(amount, max);
        }

        private static void Deposit(Hero p)
        {
            if (p.Gold <= 0)
            {
                AnsiConsole.MarkupLine("\n[red][[Error]]: You have no carried gold to deposit.[/]");
                UIHelper.Pause("Press any key to continue...");
                return;
            }

            int amount = AskAmount("How much gold to deposit?", p.Gold);
            if (amount <= 0) return;

            p.Gold -= amount;
            p.BankGold += amount;

            string text =
                $"[bold]Deposited {amount:N0}g[/]\n\n" +
                $"[cyan]Carried[/]  [yellow]{p.Gold:N0}g[/]\n" +
                $"[cyan]Banked[/]   [yellow]{p.BankGold:N0}g[/]";
            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakeCard(text, "[yellow]DEPOSIT[/]", Color.Aqua));
            UIHelper.Pause("Press any key to continue...");
        }

        private static void Withdraw(Hero p)
        {
            if (p.BankGold <= 0)
            {
                AnsiConsole.MarkupLine("\n[red][[Error]]: Your bank account is empty.[/]");
                UIHelper.Pause("Press any key to continue...");
                return;
            }

            int amount = AskAmount("How much gold to take out?", p.BankGold);
            if (amount <= 0) return;

            int fee = WithdrawFee(amount);
            if (amount <= fee)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error]]: {amount:N0}g is too small: the fee would be {fee:N0}g.[/]");
                UIHelper.Pause("Press any key to continue...");
                return;
            }

            p.BankGold -= amount;
            p.Gold += amount - fee;

            string text =
                $"[bold]Withdrew {amount:N0}g[/]\n\n" +
                $"[cyan]Fee[/]      [red]-{fee:N0}g[/] [grey]({WithdrawFeePercent}%)[/]\n" +
                $"[cyan]Received[/] [yellow]+{amount - fee:N0}g[/]\n" +
                $"[cyan]Carried[/]  [yellow]{p.Gold:N0}g[/]\n" +
                $"[cyan]Banked[/]   [yellow]{p.BankGold:N0}g[/]";
            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakeCard(text, "[yellow]WITHDRAWAL[/]", Color.Aqua));
            UIHelper.Pause("Press any key to continue...");
        }

        private static void DrawStatusLines(Hero p)
        {
            AnsiConsole.MarkupLine($"[blue]{p.SafeName}[/] | Lv {p.Level}");
            AnsiConsole.MarkupLine($"HP: {UIHelper.Bar(p.Health, p.MaxHealth)} {p.Health}/{p.MaxHealth} | MP: {UIHelper.Bar(p.Mana, p.MaxMana, "blue")} {p.Mana}/{p.MaxMana}");
        }

        private static void RunBlacksmith(Hero p)
        {
            string weaponName = p.WeaponName;
            string enhanceLabel = "Enhance " + weaponName;

            string quote = $"That {weaponName} has seen better days. Let me fix it up.";
            string message = "";

            while (true)
            {
                int area = AreaOf(p.CurrentStage);
                int maxAllowedUpgrades = area * 3;
                int upgradeCost = 50 + (25 * p.WeaponUpgrades) + (10 * p.WeaponUpgrades * p.WeaponUpgrades);
                int attackGain = 4 + (area * 2);
                bool atCap = p.WeaponUpgrades >= maxAllowedUpgrades;
                bool canAfford = p.Gold >= upgradeCost;

                string[] labels = { enhanceLabel, "Back" };
                string[] tags = { $"{upgradeCost:N0}g", "" };
                string priceColor = "yellow";
                if (!canAfford) priceColor = "red";
                string[] tagColors = { priceColor, "grey" };
                bool[] disabled = { false, false };

                int startRow = 0;
                if (atCap)
                {
                    tags[0] = "MAX";
                    disabled[0] = true;
                    startRow = 1;
                }

                string shownQuote = quote;
                if (atCap) shownQuote = "That's all I can do for now. Come back stronger.";
                string shownMessage = message;
                message = "";

                int pick = HighlightMenu.Show(
                    null,
                    labels,
                    tags,
                    () => DrawForgeHeader(p, shownQuote, shownMessage, area, maxAllowedUpgrades, upgradeCost, attackGain, atCap),
                    startRow,
                    1,
                    tagColors: tagColors,
                    disabled: disabled);

                if (pick == 1) return;

                if (!canAfford)
                {
                    message = $"[red][[Error]]: Not enough gold. You need {upgradeCost - p.Gold:N0}g more.[/]{BankHint(p)}";
                }
                else
                {
                    int oldAttack = p.AttackPower;
                    p.Gold -= upgradeCost;
                    p.WeaponUpgrades++;
                    p.AttackPower += attackGain;
                    quote = "Nice and sharp. Want another round?";
                    message = $"[green]Enhanced! Attack {oldAttack} → {p.AttackPower}.[/]";
                }
            }
        }

        private static void DrawForgeHeader(Hero p, string quote, string message, int area, int cap, int cost, int gain, bool atCap)
        {
            if (message != "") AnsiConsole.MarkupLine(message);

            int used = p.WeaponUpgrades;
            if (used > cap) used = cap;

            string bar = $"[yellow]{new string('█', used)}[/][grey]{new string('░', cap - used)}[/]";
            string enhancements = $"{bar} {p.WeaponUpgrades}/{cap}  [grey](Area {area} limit)[/]";
            if (atCap) enhancements = $"{bar} {p.WeaponUpgrades}/{cap}  [red]MAX[/] [grey](Area {area} limit)[/]";

            string text =
                $"[grey]“{Markup.Escape(quote)}”[/]\n\n" +
                $"[cyan]Your gold[/]      [yellow]{p.Gold:N0}g[/]\n" +
                $"[cyan]Enhancements[/]   {enhancements}\n";

            if (atCap)
            {
                text += $"[cyan]Attack[/]         {p.AttackPower} [grey](maxed for this area)[/]\n";
                if (area < 5) text += $"[grey]Reach Area {area + 1} to raise the limit to {cap + 3}.[/]";
                else text += "[grey]This is the highest limit.[/]";
            }
            else
            {
                text += $"[cyan]Attack[/]         {p.AttackPower} → [green]{p.AttackPower + gain}[/] [grey](+{gain})[/]\n";
                if (p.Gold >= cost) text += $"[cyan]Price[/]          [yellow]{cost:N0}g[/] [grey]→ {p.Gold - cost:N0}g left[/]";
                else text += $"[cyan]Price[/]          [red]{cost:N0}g[/] [red](need {cost - p.Gold:N0}g more)[/]";
            }

            Panel panel = new Panel(new Markup(text))
            {
                Header = new PanelHeader("[bold yellow]JULES' FORGE[/]"),
                Border = BoxBorder.Rounded,
                BorderStyle = new Style(Color.Aqua),
                Padding = new Padding(1, 0, 1, 0),
                Width = HighlightMenu.PanelWidth
            };
            AnsiConsole.Write(panel);
            AnsiConsole.WriteLine();
        }

        private static void ManualSave(Hero p, ref int slotNum)
        {
            if (SandboxSession.Active)
            {
                AnsiConsole.MarkupLine("[yellow]The sandbox hero is never saved.[/]");
                UIHelper.Pause("Press any key to continue...");
                return;
            }

            int chosen = CampaignManager.ChooseSaveSlot("SELECT SAVE SLOT", slotNum, p);
            if (chosen == 0)
            {
                AnsiConsole.MarkupLine("[yellow]Save cancelled.[/]");
            }
            else
            {
                slotNum = chosen;
                if (FileManager.SaveGame(p, slotNum, true)) ShowSaveCard(p, slotNum);
            }
            UIHelper.Pause("Press any key to continue...");
        }

        private static void ShowSaveCard(Hero p, int slot)
        {
            string text =
                $"[cyan]Slot[/]   {slot}   [grey](now your auto-save slot)[/]\n" +
                $"[cyan]Hero[/]   [blue]{p.SafeName}[/] the {p.GetType().Name} · Lv {p.Level} · Stage {p.CurrentStage}\n" +
                $"[cyan]Gold[/]   [yellow]{p.Gold:N0}g[/]   [cyan]Saved[/]  {Markup.Escape(FileManager.GetSlotInfo(slot).Saved)}";

            AnsiConsole.WriteLine();
            AnsiConsole.Write(MakeCard(text, "[bold green]GAME SAVED[/]", Color.Green));
        }

        private static Panel MakeCard(string text, string headerMarkup, Color border)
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

        private static string Change(int before, int after)
        {
            if (after == before) return "[grey]no change[/]";
            if (after > before) return $"[green]+{after - before}[/]";
            return $"[red]{after - before}[/]";
        }
    }
}
