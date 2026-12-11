using OOP_final_project.Characters;
using OOP_final_project.Core;

namespace OOP_final_project.Combat
{
    // Base class of the battle areas: hazards and terrain bonuses
    internal abstract class Arena
    {
        public const int HazardInterval = 3;

        public int AreaNumber { get; }
        public string AreaName { get; }
        public string HazardName { get; }
        public string Color { get; }
        public string Description { get; }

        protected Arena(int areaNumber, string areaName, string hazardName, string color, string description)
        {
            AreaNumber = areaNumber;
            AreaName = areaName;
            HazardName = hazardName;
            Color = color;
            Description = description;
        }

        protected virtual int RawMissChance
        {
            get { return 0; }
        }
        protected virtual int RawFatiguePercent
        {
            get { return 0; }
        }
        protected virtual int RawFreezeChance
        {
            get { return 0; }
        }
        protected virtual int RawPeriodicPercent
        {
            get { return 0; }
        }
        protected virtual string PeriodicText
        {
            get { return ""; }
        }

        protected virtual int RawRegenPercent
        {
            get { return 0; }
        }
        protected virtual string RegenText
        {
            get { return ""; }
        }

        public bool Enabled
        {
            get { return GameConfig.IsHazardEnabled(AreaNumber); }
        }

        public int MissChance
        {
            get
            {
                if (Enabled) return RawMissChance;
                return 0;
            }
        }

        public int FatiguePercent
        {
            get
            {
                if (Enabled) return RawFatiguePercent;
                return 0;
            }
        }

        public int FreezeChance
        {
            get
            {
                if (Enabled) return RawFreezeChance;
                return 0;
            }
        }

        public int PeriodicPercent
        {
            get
            {
                if (Enabled) return RawPeriodicPercent;
                return 0;
            }
        }

        public int RegenPercent
        {
            get
            {
                if (Enabled) return RawRegenPercent;
                return 0;
            }
        }

        public bool HasBonus
        {
            get { return RawRegenPercent > 0; }
        }

        public double AttackMultiplier
        {
            get { return 1.0 - (FatiguePercent / 100.0); }
        }

        public bool RollMiss(Random rng)
        {
            return MissChance > 0 && rng.Next(100) < MissChance;
        }

        public bool RollFreeze(Random rng)
        {
            return FreezeChance > 0 && rng.Next(100) < FreezeChance;
        }

        public string ShortLabel
        {
            get
            {
                if (Enabled && HazardName != "None") return HazardName;
                return "No hazard";
            }
        }

        public string InfoLine
        {
            get
            {
                if (HazardName == "None")
                {
                    if (HasBonus && !Enabled)
                        return $"[bold {Color}]Arena: {AreaName}[/] - [grey]Terrain bonus (disabled by Admin)[/]";
                    return $"[bold {Color}]Arena: {AreaName}[/] - {Description}";
                }
                if (!Enabled)
                    return $"[bold {Color}]Arena: {AreaName}[/] - [grey]{HazardName} (disabled by Admin)[/]";
                return $"[bold {Color}]Arena: {AreaName} - {HazardName}[/] - {Description}";  
            }
        }

        public string ApplyRoundEndHazard(Hero player, int round)
        {
            if (PeriodicPercent <= 0 || round % HazardInterval != 0) return "";

            int amount = Math.Max(4, player.MaxHealth * PeriodicPercent / 100);
            int dealt = player.TakeTrueDamage(amount);
            return string.Format(PeriodicText, player.SafeName, $"[{Color}]{dealt}[/]");
        }

        public string ApplyRoundEndBonus(Hero player, int round)
        {
            if (RegenPercent <= 0 || round % HazardInterval != 0) return "";
            if (player.Health >= player.MaxHealth) return "";

            int amount = Math.Max(2, player.MaxHealth * RegenPercent / 100);
            int before = player.Health;
            player.Health = Math.Min(player.MaxHealth, player.Health + amount);
            return string.Format(RegenText, player.SafeName, $"[green]{player.Health - before}[/]");
        }

        public static Arena ForArea(int area)
        {
            if (area == 1) return new ForestArena();
            else if (area == 2) return new CavesArena();
            else if (area == 3) return new TundraArena();
            else if (area == 4) return new DesertArena();
            else return new VolcanicArena();
        }

        public static Arena ForStage(int stage)
        {
            int area = ((stage - 1) / 20) + 1;
            if (area < 1) area = 1;
            if (area > 5) area = 5;
            return ForArea(area);
        }
    }

    // Forest: HP regeneration
    internal class ForestArena : Arena
    {
        private const int Regen = 5;
        public ForestArena() : base(1, "Forest", "None", "green", $"Terrain bonus: you recover {Regen}% of your Max HP every {HazardInterval} rounds.") { }
        protected override int RawRegenPercent
        {
            get { return Regen; }
        }
        protected override string RegenText
        {
            get { return "The peaceful forest soothes {0}, recovering {1} HP!"; }
        }
    }

    // Caves: player attacks can miss
    internal class CavesArena : Arena
    {
        private const int Miss = 15;
        public CavesArena() : base(2, "Caves", "Darkness", "grey", $"{Miss}% chance your attacks miss the enemy.") { }
        protected override int RawMissChance
        {
            get { return Miss; }
        }
    }

    // Tundra: hero can be frozen
    internal class TundraArena : Arena
    {
        private const int Freeze = 12;
        public TundraArena() : base(3, "Tundra", "Freezing Cold", "aqua", $"{Freeze}% chance you freeze up and lose your action for the round.") { }
        protected override int RawFreezeChance
        {
            get { return Freeze; }
        }
    }

    // Desert: lowers attack
    internal class DesertArena : Arena
    {
        private const int Fatigue = 15;
        public DesertArena() : base(4, "Desert", "Scouring Heat", "yellow", $"Fatigue lowers your attack power by {Fatigue}%.") { }
        protected override int RawFatiguePercent
        {
            get { return Fatigue; }
        }
    }

    // Volcanic: heat damage every few rounds
    internal class VolcanicArena : Arena
    {
        private const int Heat = 6;
        public VolcanicArena() : base(5, "Volcanic", "Intense Heat", "orangered1", $"Heat deals {Heat}% of your Max HP every {HazardInterval} rounds.") { }
        protected override int RawPeriodicPercent
        {
            get { return Heat; }
        }
        protected override string PeriodicText
        {
            get { return "The intense volcanic heat scorches {0} for {1} damage!"; }
        }
    }
}
