using OOP_final_project.Combat;
using Spectre.Console;

namespace OOP_final_project.Core
{
    // Game-wide settings
    internal class GameConfig
    {
        private const string ConfigFilePath = "game_config.txt";

        public static readonly string[] DifficultyNames = { "Normal", "Hard", "Extreme" };
        public static readonly double[] DifficultyMultipliers = { 1.0, 1.25, 1.5 };

        private static int difficultyIndex = 0;

        private static readonly bool[] hazardEnabled = { true, true, true, true, true };

        public static bool StatusEffectsEnabled { get; set; } = true;

        public static int DifficultyIndex      
        {
            get { return difficultyIndex; }
            set { difficultyIndex = Math.Max(0, Math.Min(DifficultyNames.Length - 1, value)); }
        }

        public static string DifficultyName
        {
            get { return DifficultyNames[difficultyIndex]; }
        }

        public static double Multiplier
        {
            get { return DifficultyMultipliers[difficultyIndex]; }
        }

        public static double RewardMultiplier
        {
            get { return 1.0 + (Multiplier - 1.0) * 0.5; }
        }

        public static void ApplyDifficulty(Enemy e)
        {
            if (difficultyIndex == 0) return;

            e.MaxHealth = (int)(e.MaxHealth * Multiplier);
            e.Health = e.MaxHealth;
            e.AttackPower = (int)(e.AttackPower * Multiplier);
            e.ExpReward = (int)(e.ExpReward * RewardMultiplier);
            e.GoldReward = (int)(e.GoldReward * RewardMultiplier);
        }

        public static bool IsHazardEnabled(int area)
        {
            return area >= 1 && area <= hazardEnabled.Length && hazardEnabled[area - 1];
        }

        public static void SetHazard(int area, bool on)
        {
            if (area >= 1 && area <= hazardEnabled.Length) hazardEnabled[area - 1] = on;
        }

        public static void SetAllHazards(bool on)
        {
            for (int i = 0; i < hazardEnabled.Length; i++) hazardEnabled[i] = on;
        }

        public static void ResetToDefaults()
        {
            difficultyIndex = 0;
            StatusEffectsEnabled = true;
            SetAllHazards(true);
            Save();
        }

        public static void Save()
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(ConfigFilePath))
                {
                    int statusValue = 0;
                    if (StatusEffectsEnabled) statusValue = 1;

                    writer.WriteLine($"StatusEffects={statusValue}");
                    for (int i = 0; i < hazardEnabled.Length; i++)
                    {
                        int hazardValue = 0;
                        if (hazardEnabled[i]) hazardValue = 1;
                        writer.WriteLine($"Hazard{i + 1}={hazardValue}");
                    }
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error saving settings]]: {Markup.Escape(ex.Message)}[/]");
            }
        }

        public static void Load()
        {
            if (!File.Exists(ConfigFilePath)) return;

            try
            {
                string[] lines = FileManager.ReadLines(ConfigFilePath);
                foreach (string line in lines)
                {
                    string[] parts = line.Split('=');
                    if (parts.Length != 2) continue;

                    try
                    {
                        int value = int.Parse(parts[1].Trim());
                        string key = parts[0].Trim();

                        if (key == "StatusEffects") StatusEffectsEnabled = value != 0;
                        else if (key.StartsWith("Hazard"))
                        {
                            int area = int.Parse(key.Substring(6));
                            SetHazard(area, value != 0);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"\n[red][[Error loading settings]]: {Markup.Escape(ex.Message)}[/]");
            }
        }
    }
}
