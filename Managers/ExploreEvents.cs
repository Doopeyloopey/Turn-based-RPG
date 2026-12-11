using OOP_final_project.Characters;
using OOP_final_project.Combat;
using OOP_final_project.Core;

namespace OOP_final_project.Managers
{
    // Result of an explore route
    internal class ExploreOutcome
    {
        public string Message { get; }
        public bool AmbushTriggered { get; }
        public List<string> Notices { get; } = new List<string>();

        public bool GainedExp { get; }

        public ExploreOutcome(string message) : this(message, false, false) { }

        public ExploreOutcome(string message, bool ambushTriggered, bool gainedExp)
        {
            Message = message;
            AmbushTriggered = ambushTriggered;
            GainedExp = gainedExp;
        }
    }

    // Base class of the explore routes
    internal abstract class ExploreEvent
    {
        private static readonly int[] GoldPerArea = { 20, 50, 100, 190, 400 };
        private static readonly int[] ExpPerStage = { 18, 45, 90, 170, 340 };
        private const int LootVarianceLow = 80;
        private const int LootVarianceHigh = 120;

        public abstract string Title { get; }
        public abstract string Description { get; }

        public virtual string Risk
        {
            get { return ""; }
        }

        public abstract ExploreOutcome Run(Hero p, int stage);

        protected static int AreaOf(int stage)
        {
            int area = ((stage - 1) / 20) + 1;
            if (area < 1) area = 1;
            if (area > 5) area = 5;
            return area;
        }

        protected static int Roll()
        {
            return CombatManager.Rng.Next(100);
        }

        protected static int GoldFor(int stage, int percent)
        {
            int gold = GoldPerArea[AreaOf(stage) - 1] * percent / 100;
            gold = gold * CombatManager.Rng.Next(LootVarianceLow, LootVarianceHigh + 1) / 100;
            return Math.Max(1, gold);
        }

        protected static int ExpFor(int stage, int percent)
        {
            int localStage = ((stage - 1) % 20) + 1;
            int exp = ExpPerStage[AreaOf(stage) - 1] * localStage * percent / 100;
            return Math.Max(1, exp);
        }

        protected static string GiveItem(Hero p, string key)
        {
            ItemDefinition def = ItemFactory.Find(key);
            if (p.AddItem(key)) return $"[green]Found a {def.Name}![/]";
            return $"[yellow]Found a {def.Name}, but you cannot carry any more.[/]";
        }
    }

    // Safe route with small loot
    internal class CautiousPathEvent : ExploreEvent
    {
        private const int AmbushBaseChance = 10;
        private const int AmbushPerDifficultyTier = 5;
        private const int NoAmbushBelowHpPercent = 30;
        private const int GoldPercent = 30;
        private const int PotionChance = 15;

        public override string Title
        {
            get { return "Cautious path"; }
        }
        public override string Description
        {
            get { return "small loot, a small chance of an ambush"; }
        }
        public override string Risk
        {
            get { return "Low"; }
        }

        public override ExploreOutcome Run(Hero p, int stage)
        {
            bool healthyEnough = p.Health * 100 >= p.MaxHealth * NoAmbushBelowHpPercent;
            int ambushChance = AmbushBaseChance + (AmbushPerDifficultyTier * GameConfig.DifficultyIndex);

            if (healthyEnough && Roll() < ambushChance)
                return new ExploreOutcome("[bold red]AMBUSH![/] An enemy jumps out of the shadows!", true, false);

            int gold = GoldFor(stage, GoldPercent);
            p.Gold += gold;
            string message = $"You creep along the safe path and find [yellow]{gold}g[/].";

            if (Roll() < PotionChance) message += "\n" + GiveItem(p, "HealthPotion");
            return new ExploreOutcome(message);
        }
    }

    // Route with loot or a trap
    internal class MarkedTrailEvent : ExploreEvent
    {
        private const int LootChance = 55;
        private const int DamageTrapChance = 30;

        private const int GoldExpChance = 60;
        private const int HealthPotionChance = 20;
        private const int GoldPercent = 60;
        private const int ExpPercent = 50;

        private const int TrapDamagePercent = 20;
        private const int TrapMaxOfCurrentPercent = 50;
        private const int TrapFloorPercent = 25;

        public override string Title
        {
            get { return "Marked trail"; }
        }
        public override string Description
        {
            get { return "better loot, but it may be trapped"; }
        }
        public override string Risk
        {
            get { return "Medium"; }
        }

        public override ExploreOutcome Run(Hero p, int stage)
        {
            int roll = Roll();
            if (roll < LootChance) return Loot(p, stage);
            if (roll < LootChance + DamageTrapChance) return new ExploreOutcome(DamageTrap(p));
            return new ExploreOutcome(StatusTrap(p, stage));
        }

        private ExploreOutcome Loot(Hero p, int stage)
        {
            int roll = Roll();
            if (roll < GoldExpChance)
            {
                int gold = GoldFor(stage, GoldPercent);
                int exp = ExpFor(stage, ExpPercent);
                p.Gold += gold;
                ExploreOutcome found = new ExploreOutcome($"[yellow]You follow the marks to an old stash: +{gold}g, +{exp} EXP![/]", false, true);
                p.GainExperience(exp, found.Notices);
                return found;
            }
            if (roll < GoldExpChance + HealthPotionChance) return new ExploreOutcome(GiveItem(p, "HealthPotion"));
            return new ExploreOutcome(GiveItem(p, "ManaPotion"));
        }

        private string DamageTrap(Hero p)
        {
            int damage = p.MaxHealth * TrapDamagePercent / 100;
            int halfOfCurrent = p.Health * TrapMaxOfCurrentPercent / 100;
            int roomAboveFloor = p.Health - (p.MaxHealth * TrapFloorPercent / 100);

            if (damage > halfOfCurrent) damage = halfOfCurrent;
            if (damage > roomAboveFloor) damage = roomAboveFloor;

            if (damage <= 0) return "[red]A trap snaps shut, but you are too weak to trigger it fully. You take no damage.[/]";

            p.Health -= damage;
            return $"[red]You step on a hidden trap and take {damage} damage![/]";
        }

        private string StatusTrap(Hero p, int stage)
        {
            string kind = StatusForArea(AreaOf(stage));
            StatusEffect effect = StatusEffectFactory.Create(kind);

            if (effect == null || !GameConfig.StatusEffectsEnabled)
                return "[yellow]You notice a trap in time and walk around it.[/]";

            return "[red]A trap releases something nasty![/]\n" + p.AddStatus(effect);
        }

        private static string StatusForArea(int area)
        {
            if (area == 2) return "Bleed";
            else if (area == 3) return "Frostbite";
            else if (area == 5) return "Burn";
            else return "Poison";
        }
    }

    // Pure gamble route
    internal class ShrineGambleEvent : ExploreEvent
    {
        private const int FullRestoreChance = 60;
        private const int HalfHpChance = 30;
        private const int MaxRests = 3;

        public override string Title
        {
            get { return "Gambler's shrine"; }
        }
        public override string Description
        {
            get { return "60% full heal, 30% lose half your HP, 10% left on 1 HP"; }
        }
        public override string Risk
        {
            get { return "High"; }
        }

        public override ExploreOutcome Run(Hero p, int stage)
        {
            int roll = Roll();

            if (roll < FullRestoreChance)
            {
                p.Health = p.MaxHealth;
                p.Mana = p.MaxMana;
                return new ExploreOutcome("[green]The shrine glows warmly. Your HP and MP are fully restored![/]");
            }

            if (roll < FullRestoreChance + HalfHpChance)
            {
                p.Health = Math.Max(1, p.Health / 2);
                return new ExploreOutcome($"[red]The shrine drains you! Your HP drops to {p.Health}.[/]");
            }

            p.Health = 1;
            string message = "[bold red]The shrine takes almost everything! You are left on 1 HP![/]";
            if (p.RestCount >= MaxRests)
            {
                p.RestCount = MaxRests - 1;
                message += "\n[cyan]The shrine pities you: you get one extra camp rest in this block.[/]";
            }
            return new ExploreOutcome(message);
        }
    }
}
