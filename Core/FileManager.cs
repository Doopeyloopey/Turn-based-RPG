using OOP_final_project.Characters;
using Spectre.Console;

namespace OOP_final_project.Core
{
    // Information about one save slot
    internal class SlotInfo
    {
        public bool Exists { get; set; }
        public bool Corrupted { get; set; }
        public string Name { get; set; } = "";
        public string ClassName { get; set; } = "";
        public string Level { get; set; } = "";
        public string Stage { get; set; } = "";
        public string Gold { get; set; } = "";
        public string Saved { get; set; } = "";
    }

    // Saves and loads game files
    internal class FileManager
    {
        private static string historyFilePath = "battle_history.txt";

        public static string CurrentOwner { get; set; }

        private static bool HasOwner => !string.IsNullOrEmpty(CurrentOwner);

        private static string SlotPathFor(string owner, int slotNumber)
        {
            return Path.Combine(AuthManager.PlayersRoot, owner, $"save_slot{slotNumber}.txt");
        }

        private static string SlotPath(int slotNumber)
        {
            return SlotPathFor(CurrentOwner, slotNumber);
        }

        public static string[] ReadLines(string path)
        {
            List<string> lines = new List<string>();
            using (StreamReader reader = File.OpenText(path))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lines.Add(line);
                }
            }
            return lines.ToArray();
        }

        private static Dictionary<string, string> ReadSaveFile(string path)
        {
            string[] lines = ReadLines(path);

            if (lines.Length > 0 && lines[0].IndexOf('=') < 0 && !lines[0].StartsWith("#"))
            {
                return ConvertOldFormat(lines);
            }

            Dictionary<string, string> data = new Dictionary<string, string>();
            foreach (string line in lines)
            {
                if (line.Trim().Length == 0 || line.StartsWith("#")) continue;

                int equals = line.IndexOf('=');
                if (equals <= 0) continue;

                string key = line.Substring(0, equals).Trim();
                string value = line.Substring(equals + 1).Trim();
                data[key] = value;
            }
            return data;
        }

        private static Dictionary<string, string> ConvertOldFormat(string[] lines)
        {
            string[] keys = { "Name", "Class", "Level", "Health", "MaxHealth", "AttackPower", "DefensePower",
                              "Mana", "MaxMana", "Speed", "CurrentStage", "HighestUnlockedArea", "Gold",
                              "WeaponUpgrades", "Experience", "RestCount", "ExploreCount" };

            Dictionary<string, string> data = new Dictionary<string, string>();
            for (int i = 0; i < keys.Length && i < lines.Length; i++)
            {
                data[keys[i]] = lines[i].Trim();
            }

            int index = keys.Length;
            int itemCount;
            if (index < lines.Length && int.TryParse(lines[index], out itemCount))
            {
                index++;
                List<string> items = new List<string>();
                for (int n = 0; n < itemCount && index < lines.Length; n++)
                {
                    items.Add(lines[index].Trim());
                    index++;
                }
                data["Inventory"] = string.Join(",", items);

                if (index < lines.Length) data["LastTrackedBlock"] = lines[index].Trim();
            }
            return data;
        }

        private static bool IsValidSave(Dictionary<string, string> data)
        {
            return data.ContainsKey("Name") && data.ContainsKey("Class");
        }

        private static int GetInt(Dictionary<string, string> data, string key, int fallback)
        {
            string text;
            int value;
            if (data.TryGetValue(key, out text) && int.TryParse(text, out value)) return value;
            return fallback;
        }

        private static string GetText(Dictionary<string, string> data, string key, string fallback)
        {
            string text;
            if (data.TryGetValue(key, out text)) return text;
            return fallback;
        }

        private static void WriteField(StreamWriter writer, string key, object value)
        {
            writer.WriteLine(key + "=" + value);
        }

        public static bool SlotHasData(int slotNumber)
        {
            return HasOwner && slotNumber >= 1 && slotNumber <= 5 && File.Exists(SlotPath(slotNumber));
        }

        public static bool DeleteSlot(int slotNumber)
        {
            if (!SlotHasData(slotNumber)) return false;
            try
            {
                File.Delete(SlotPath(slotNumber));
                return true;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error deleting slot]]: {Markup.Escape(ex.Message)}[/]");
                return false;
            }
        }

        public static bool SaveGame(Hero player, int slotNumber, bool silent = false)
        {
            if (slotNumber < 1 || slotNumber > 5) return false;

            if (SandboxSession.Active) return false;

            if (!HasOwner)
            {
                AnsiConsole.MarkupLine("\n[red][[Error saving file]]: no player is logged in, so there is nowhere to save.[/]");
                return false;
            }

            try  
            {
                Directory.CreateDirectory(Path.Combine(AuthManager.PlayersRoot, CurrentOwner));

                using (StreamWriter writer = new StreamWriter(SlotPath(slotNumber)))
                {
                    writer.WriteLine($"# Combat Simulator save file - slot {slotNumber}");  
                    writer.WriteLine("# Format: Key=Value (one per line). Lines starting with # are comments.");
                    writer.WriteLine();

                    writer.WriteLine("# --- Hero ---");
                    WriteField(writer, "Name", player.Name);
                    WriteField(writer, "Class", player.GetType().Name);
                    WriteField(writer, "Level", player.Level);
                    WriteField(writer, "Experience", player.Experience);
                    WriteField(writer, "Difficulty", player.Difficulty);
                    writer.WriteLine();

                    writer.WriteLine("# --- Stats ---");
                    WriteField(writer, "Health", player.Health);
                    WriteField(writer, "MaxHealth", player.MaxHealth);
                    WriteField(writer, "Mana", player.Mana);
                    WriteField(writer, "MaxMana", player.MaxMana);
                    WriteField(writer, "AttackPower", player.AttackPower);
                    WriteField(writer, "DefensePower", player.DefensePower);
                    WriteField(writer, "Speed", player.Speed);
                    writer.WriteLine();

                    writer.WriteLine("# --- Progress ---");
                    WriteField(writer, "CurrentStage", player.CurrentStage);
                    WriteField(writer, "HighestUnlockedArea", player.HighestUnlockedArea);
                    WriteField(writer, "Gold", player.Gold);
                    WriteField(writer, "BankGold", player.BankGold);
                    WriteField(writer, "WeaponUpgrades", player.WeaponUpgrades);
                    WriteField(writer, "RestCount", player.RestCount);
                    WriteField(writer, "ExploreCount", player.ExploreCount);
                    WriteField(writer, "LastTrackedBlock", player.LastTrackedBlock);
                    writer.WriteLine();

                    writer.WriteLine("# --- Inventory (comma separated) ---");
                    WriteField(writer, "Inventory", string.Join(",", player.Inventory));
                }
                if (!silent) AnsiConsole.MarkupLine($"\n[green][[Success]]: Game saved to Slot {slotNumber}.[/]");
                return true;
            }
            catch (UnauthorizedAccessException)  
            {
                AnsiConsole.MarkupLine("\n[red][[Error saving file]]: No permission to write the save file.[/]");
            }
            catch (IOException ex)  
            {
                AnsiConsole.MarkupLine($"\n[red][[Error saving file]]: {Markup.Escape(ex.Message)}[/]");
            }
            return false;
        }

        public static Hero LoadGame(int slotNumber, bool silent = false)
        {
            if (slotNumber < 1 || slotNumber > 5) return null;

            if (!HasOwner || !File.Exists(SlotPath(slotNumber)))
            {
                AnsiConsole.MarkupLine($"\n[red][[Error]]: No save data found in slot {slotNumber}.[/]");
                return null;
            }

            try
            {
                Dictionary<string, string> data = ReadSaveFile(SlotPath(slotNumber));
                if (!IsValidSave(data))
                {
                    throw new InvalidSaveFileException(slotNumber);
                }

                string name = data["Name"];
                string className = data["Class"];

                Hero loadedHero = className switch
                {
                    "Warrior" => new Warrior(name),
                    "Knight" => new Knight(name),
                    "Warlord" => new Warlord(name),
                    "Mage" => new Mage(name),
                    "Sorcerer" => new Sorcerer(name),
                    "Wizard" => new Wizard(name),
                    "Rogue" => new Rogue(name),
                    "Shadow" => new Shadow(name),
                    "Assassin" => new Assassin(name),
                    _ => new Warrior(name)
                };

                loadedHero.Level = GetInt(data, "Level", loadedHero.Level);
                loadedHero.Experience = GetInt(data, "Experience", 0);
                loadedHero.Health = GetInt(data, "Health", loadedHero.Health);
                loadedHero.MaxHealth = GetInt(data, "MaxHealth", loadedHero.MaxHealth);
                loadedHero.Mana = GetInt(data, "Mana", loadedHero.Mana);
                loadedHero.MaxMana = GetInt(data, "MaxMana", loadedHero.MaxMana);
                loadedHero.AttackPower = GetInt(data, "AttackPower", loadedHero.AttackPower);
                loadedHero.DefensePower = GetInt(data, "DefensePower", loadedHero.DefensePower);
                loadedHero.Speed = GetInt(data, "Speed", loadedHero.Speed);
                loadedHero.CurrentStage = GetInt(data, "CurrentStage", 1);
                loadedHero.Gold = Math.Max(0, GetInt(data, "Gold", 60));
                loadedHero.BankGold = Math.Max(0, GetInt(data, "BankGold", 0));
                loadedHero.WeaponUpgrades = GetInt(data, "WeaponUpgrades", 0);
                loadedHero.RestCount = GetInt(data, "RestCount", 0);
                loadedHero.ExploreCount = GetInt(data, "ExploreCount", 0);

                int savedDifficulty = GetInt(data, "Difficulty", 0);
                if (savedDifficulty < 0 || savedDifficulty >= GameConfig.DifficultyNames.Length) savedDifficulty = 0;
                loadedHero.Difficulty = savedDifficulty;

                int unlockedArea = GetInt(data, "HighestUnlockedArea", 1);
                loadedHero.HighestUnlockedArea = unlockedArea > 0 ? unlockedArea : 1;

                int lastBlock = GetInt(data, "LastTrackedBlock", 1);
                loadedHero.LastTrackedBlock = lastBlock > 0 ? lastBlock : 1;

                if (data.ContainsKey("Inventory"))
                {
                    List<string> loadedInventory = new List<string>();
                    string[] items = data["Inventory"].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string rawItem in items)
                    {
                        string item = rawItem.Trim();
                        if (item == "Potion") item = "HealthPotion";
                        loadedInventory.Add(item);
                    }
                    loadedHero.Inventory = loadedInventory;
                }

                if (!silent) AnsiConsole.MarkupLine($"\n[green][[Success]]: Loaded {loadedHero.SafeName} the {loadedHero.GetType().Name} from Slot {slotNumber}![/]");
                return loadedHero;
            }
            catch (UnauthorizedAccessException)
            {
                AnsiConsole.MarkupLine("\n[red][[Error loading file]]: No permission to read the save file.[/]");
                return null;
            }
            catch (IOException ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error loading file]]: {Markup.Escape(ex.Message)}[/]");
                return null;
            }
        }

        public static string FormatSavedTime(DateTime time)
        {
            DateTime today = DateTime.Today;

            if (time.Date == today) return "Today " + time.ToString("HH:mm");
            if (time.Date == today.AddDays(-1)) return "Yesterday " + time.ToString("HH:mm");
            if (time.Year == today.Year) return time.ToString("MMM d");
            return time.ToString("MMM d, yyyy");
        }

        public static SlotInfo GetSlotInfo(int slotNumber)
        {
            SlotInfo info = new SlotInfo();
            if (!SlotHasData(slotNumber)) return info;

            info.Exists = true;
            info.Saved = FormatSavedTime(File.GetLastWriteTime(SlotPath(slotNumber)));
            try
            {
                Dictionary<string, string> data = ReadSaveFile(SlotPath(slotNumber));
                if (IsValidSave(data))
                {
                    info.Name = data["Name"];
                    info.ClassName = data["Class"];
                    info.Level = GetText(data, "Level", "?");
                    info.Stage = GetText(data, "CurrentStage", "?");
                    int goldAmount;
                    if (int.TryParse(GetText(data, "Gold", "?"), out goldAmount)) info.Gold = goldAmount.ToString("N0");
                    else info.Gold = "?";
                }
                else info.Corrupted = true;
            }
            catch (IOException) { info.Corrupted = true; }
            catch (UnauthorizedAccessException) { info.Corrupted = true; }
            return info;
        }

        public static int CountSavedSlots()
        {
            int count = 0;
            for (int i = 1; i <= 5; i++)
            {
                if (SlotHasData(i)) count++;
            }
            return count;
        }

        public static int CountSavedSlotsFor(string owner)
        {
            int count = 0;
            for (int i = 1; i <= 5; i++)
            {
                if (File.Exists(SlotPathFor(owner, i))) count++;
            }
            return count;
        }

        public static int GetLastSavedSlot()
        {
            int best = 0;
            DateTime bestTime = DateTime.MinValue;
            for (int i = 1; i <= 5; i++)
            {
                if (!SlotHasData(i)) continue;
                DateTime t = File.GetLastWriteTime(SlotPath(i));
                if (best == 0 || t > bestTime) { best = i; bestTime = t; }
            }
            return best;
        }

        public static DateTime GetLastSavedTime()
        {
            DateTime best = DateTime.MinValue;
            for (int i = 1; i <= 5; i++)
            {
                if (!SlotHasData(i)) continue;
                DateTime t = File.GetLastWriteTime(SlotPath(i));
                if (t > best) best = t;
            }
            return best;
        }

        private static string[] ReadHistory()
        {
            if (!File.Exists(historyFilePath)) return new string[0];

            string[] lines = File.ReadAllLines(historyFilePath);
            if (!HasOwner) return lines;

            string tag = "| Player: " + CurrentOwner;
            List<string> mine = new List<string>();
            foreach (string line in lines)
            {
                if (line.EndsWith(tag, StringComparison.Ordinal)) mine.Add(line);
            }
            return mine.ToArray();
        }

        public static string[] GetRecentBattles(int count)
        {
            try
            {
                string[] lines = ReadHistory();
                int start = Math.Max(0, lines.Length - count);
                string[] result = new string[lines.Length - start];
                Array.Copy(lines, start, result, 0, result.Length);
                return result;
            }
            catch
            {
                return new string[0];
            }
        }

        public static void LogBattleResult(string winner, int rounds, string details)
        {
            if (SandboxSession.Active) return;

            try
            {
                string who = HasOwner ? $" | Player: {CurrentOwner}" : "";
                using StreamWriter writer = new(historyFilePath, true);
                writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Winner: {winner} | Rounds: {rounds} | {details}{who}");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red][[Error logging battle]]: {Markup.Escape(ex.Message)}[/]");
            }
        }

        public static void ViewBattleHistory(int lastCount = 0, bool hidePlayer = false)
        {
            try
            {
                string[] lines = ReadHistory();
                if (lines.Length == 0)
                {
                    AnsiConsole.MarkupLine("[grey]No battle history logs found.[/]");
                    return;
                }

                int startIndex = 0;
                if (lastCount > 0 && lines.Length > lastCount) startIndex = lines.Length - lastCount;

                Table table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Aqua);
                table.AddColumn(new TableColumn("[white]Date[/]"));
                table.AddColumn(new TableColumn("[white]Winner[/]"));
                table.AddColumn(new TableColumn("[white]Rounds[/]").RightAligned());
                table.AddColumn(new TableColumn("[white]Result[/]"));
                table.AddColumn(new TableColumn("[white]Dealt / Taken[/]").RightAligned());
                if (!hidePlayer) table.AddColumn(new TableColumn("[white]Player[/]"));

                for (int i = lines.Length - 1; i >= startIndex; i--)
                {
                    string[] cells = ParseHistoryLine(lines[i]);
                    if (hidePlayer) table.AddRow(cells[0], cells[1], cells[2], cells[3], cells[4]);
                    else table.AddRow(cells[0], cells[1], cells[2], cells[3], cells[4], cells[5]);
                }
                AnsiConsole.Write(table);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red][[Error reading history]]: {Markup.Escape(ex.Message)}[/]");
            }
        }

        private static string[] ParseHistoryLine(string line)
        {
            string date = "";
            string winner = "";
            string rounds = "";
            string result = "";
            string damage = "[grey]-[/]";
            string player = "";

            const string winnerMark = "] Winner: ";
            string[] parts = line.Split(new string[] { " | " }, StringSplitOptions.None);

            bool fits = parts.Length >= 3
                        && parts[0].StartsWith("[")
                        && parts[0].Contains(winnerMark)
                        && parts[1].StartsWith("Rounds: ");

            if (!fits)
            {
                return new string[] { "", "", "", Markup.Escape(line), damage, "" };
            }

            int close = parts[0].IndexOf(winnerMark);
            date = parts[0].Substring(1, close - 1);
            if (date.Length > 16) date = date.Substring(0, 16);
            winner = parts[0].Substring(close + winnerMark.Length);
            rounds = parts[1].Substring("Rounds: ".Length);

            for (int i = 2; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.StartsWith("Player: ")) player = part.Substring("Player: ".Length);
                else if (part.StartsWith("Dealt ")) damage = ParseDamage(part);
                else if (result == "") result = part;
                else result += " | " + part;
            }
            result = result.Replace(" on Stage ", " · Stage ");

            string winnerColor = "green";
            if (winner.EndsWith(")") && winner.Contains(" (")) winnerColor = "red";

            return new string[]
            {
                $"[grey]{Markup.Escape(date)}[/]",
                $"[{winnerColor}]{Markup.Escape(winner)}[/]",
                Markup.Escape(rounds),
                Markup.Escape(result),
                damage,
                player == "" ? "[grey]-[/]" : $"[blue]{Markup.Escape(player)}[/]"
            };
        }

        private static string ParseDamage(string text)
        {
            int dealt = 0;
            int taken = 0;
            bool gotDealt = false;
            bool gotTaken = false;

            foreach (string piece in text.Split(','))
            {
                string p = piece.Trim();
                if (p.StartsWith("Dealt ")) gotDealt = int.TryParse(p.Substring(6), out dealt);
                else if (p.StartsWith("Taken ")) gotTaken = int.TryParse(p.Substring(6), out taken);
            }

            if (gotDealt && gotTaken) return $"[green]{dealt}[/] / [red]{taken}[/]";
            return "[grey]-[/]";
        }
    }
}
