using OOP_final_project.Characters;
using Spectre.Console;

namespace OOP_final_project.Core
{
    // One player's battle record
    internal class PlayerStats
    {
        public string Player { get; set; } = "";
        public int Wins { get; set; }
        public int Defeats { get; set; }
        public int TotalRounds { get; set; }
        public int HighestStage { get; set; }
        public int HighestLevel { get; set; }
        public string HeroClass { get; set; } = "-";

        public int TotalBattles
        {
            get { return Wins + Defeats; }
        }

        public double WinRate
        {
            get { return TotalBattles == 0 ? 0 : 100.0 * Wins / TotalBattles; }
        }

        public double DefeatRate
        {
            get { return TotalBattles == 0 ? 0 : 100.0 * Defeats / TotalBattles; }
        }
    }

    // Saves and loads player statistics
    internal static class StatsManager
    {
        private const string StatsFileName = "stats.txt";

        public static readonly string[] ClassOrder =
        {
            "Warrior", "Knight", "Warlord",
            "Mage", "Sorcerer", "Wizard",
            "Rogue", "Shadow", "Assassin"
        };

        private static string StatsPathFor(string owner)
        {
            return Path.Combine(AuthManager.PlayersRoot, owner, StatsFileName);
        }

        private static PlayerStats[] LoadModes(string owner)
        {
            PlayerStats[] modes = new PlayerStats[GameConfig.DifficultyNames.Length];
            for (int i = 0; i < modes.Length; i++) modes[i] = new PlayerStats { Player = owner };

            string path = StatsPathFor(owner);
            if (!File.Exists(path)) return modes;

            try
            {
                foreach (string line in FileManager.ReadLines(path))
                {
                    int equals = line.IndexOf('=');
                    if (equals <= 0) continue;

                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1).Trim();
                    int.TryParse(value, out int number);

                    int mode = 0;
                    int dot = key.IndexOf('.');
                    if (dot > 0)
                    {
                        mode = Array.IndexOf(GameConfig.DifficultyNames, key.Substring(0, dot));
                        if (mode < 0) continue;
                        key = key.Substring(dot + 1);
                    }

                    PlayerStats stats = modes[mode];
                    switch (key)
                    {
                        case "Wins": stats.Wins = number; break;
                        case "Defeats": stats.Defeats = number; break;
                        case "TotalRounds": stats.TotalRounds = number; break;
                        case "HighestStage": stats.HighestStage = number; break;
                        case "HighestLevel": stats.HighestLevel = number; break;
                        case "HeroClass": stats.HeroClass = value.Length > 0 ? value : "-"; break;
                    }
                }
            }
            catch (Exception)
            {
            }
            return modes;
        }

        private static int ClampMode(int mode)
        {
            return Math.Max(0, Math.Min(GameConfig.DifficultyNames.Length - 1, mode));
        }

        public static PlayerStats Load(string owner, int mode)
        {
            return LoadModes(owner)[ClampMode(mode)];
        }

        public static PlayerStats Load(string owner)
        {
            PlayerStats total = new PlayerStats { Player = owner };
            foreach (PlayerStats m in LoadModes(owner))
            {
                total.Wins += m.Wins;
                total.Defeats += m.Defeats;
                total.TotalRounds += m.TotalRounds;
                if (m.HighestStage > total.HighestStage) total.HighestStage = m.HighestStage;

                if (m.HighestLevel > total.HighestLevel || (m.HighestLevel == total.HighestLevel && total.HeroClass == "-"))
                {
                    total.HighestLevel = m.HighestLevel;
                    total.HeroClass = m.HeroClass;
                }
            }
            return total;
        }

        public static List<PlayerStats> LoadAll()
        {
            List<PlayerStats> all = new List<PlayerStats>();
            foreach (string name in AuthManager.GetPlayerNames())
            {
                all.Add(Load(name));
            }
            return all;
        }

        public static List<PlayerStats> LoadAll(int mode)
        {
            List<PlayerStats> all = new List<PlayerStats>();
            foreach (string name in AuthManager.GetPlayerNamesByCreation())
            {
                all.Add(Load(name, mode));
            }
            return all;
        }

        private static void Save(string owner, PlayerStats[] modes)
        {
            Directory.CreateDirectory(Path.Combine(AuthManager.PlayersRoot, owner));

            using (StreamWriter writer = new StreamWriter(StatsPathFor(owner)))
            {
                for (int i = 0; i < modes.Length; i++)
                {
                    string prefix = GameConfig.DifficultyNames[i] + ".";
                    writer.WriteLine(prefix + "Wins=" + modes[i].Wins);
                    writer.WriteLine(prefix + "Defeats=" + modes[i].Defeats);
                    writer.WriteLine(prefix + "TotalRounds=" + modes[i].TotalRounds);
                    writer.WriteLine(prefix + "HighestStage=" + modes[i].HighestStage);
                    writer.WriteLine(prefix + "HighestLevel=" + modes[i].HighestLevel);
                    writer.WriteLine(prefix + "HeroClass=" + modes[i].HeroClass);
                }
            }
        }

        private static void ApplyHero(PlayerStats stats, Hero hero)
        {
            if (hero.Level >= stats.HighestLevel)
            {
                stats.HighestLevel = hero.Level;
                stats.HeroClass = hero.GetType().Name;
            }
        }

        public static void RecordBattle(Hero hero, bool won, int rounds, int stage)
        {
            if (SandboxSession.Active)
            {
                SandboxSession.RecordBattle(won, rounds, stage);
                return;
            }

            string owner = FileManager.CurrentOwner;
            if (string.IsNullOrEmpty(owner)) return;

            try
            {
                PlayerStats[] modes = LoadModes(owner);
                PlayerStats stats = modes[ClampMode(hero.Difficulty)];

                if (won) stats.Wins++;
                else stats.Defeats++;

                stats.TotalRounds += Math.Max(0, rounds);
                if (stage > stats.HighestStage) stats.HighestStage = stage;
                ApplyHero(stats, hero);

                Save(owner, modes);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red][[Error saving statistics]]: {Markup.Escape(ex.Message)}[/]");
            }
        }

        public static void RecordHero(Hero hero)
        {
            if (SandboxSession.Active) return;

            string owner = FileManager.CurrentOwner;
            if (string.IsNullOrEmpty(owner)) return;

            try
            {
                PlayerStats[] modes = LoadModes(owner);
                ApplyHero(modes[ClampMode(hero.Difficulty)], hero);
                Save(owner, modes);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red][[Error saving statistics]]: {Markup.Escape(ex.Message)}[/]");
            }
        }
    }
}
