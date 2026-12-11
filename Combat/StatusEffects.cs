using OOP_final_project.Characters;

namespace OOP_final_project.Combat
{
    // Base class of status effects
    internal abstract class StatusEffect
    {
        public string Name { get; }
        public string Color { get; }
        public int Turns { get; set; }

        protected StatusEffect(string name, string color, int turns)
        {
            Name = name;
            Color = color;
            Turns = turns;
        }

        public string Label
        {
            get { return $"[{Color}]{Name} ({Turns})[/]"; }
        }

        public abstract string Tick(Entity target);

        public virtual void OnApply(Entity target) { }
        public virtual void OnExpire(Entity target) { }

        public virtual bool SkipsAction
        {
            get { return false; }
        }

        public virtual string SkipWord
        {
            get { return "stunned"; }
        }

        public virtual string OnHitTaken(Entity target)
        {
            return "";
        }

        public virtual string AppliedMessage(Entity target)
        {
            return $"{target.SafeName} is [{Color}]{Name}[/] for {Turns} rounds!";
        }

        protected static int PercentOfMax(Entity target, int percent)
        {
            int amount = target.MaxHealth * percent / 100;
            amount = amount * target.StatusDamagePercent / 100;
            return Math.Max(2, amount);
        }

        protected string DamageLine(Entity target, int amount, string text)
        {
            int dealt = target.TakeTrueDamage(amount);
            return $"[{Color}]{Name}[/]: {target.SafeName} {text} [{Color}]{dealt}[/] damage!";
        }
    }

    // Poison effect
    internal class PoisonEffect : StatusEffect
    {
        public const int TickPercent = 4;
        public PoisonEffect() : base("Poison", "green", 3) { }

        public override string Tick(Entity target)
        {
            return DamageLine(target, PercentOfMax(target, TickPercent), "suffers from venom for");
        }
    }

    // Burn effect
    internal class BurnEffect : StatusEffect
    {
        public const int TickPercent = 5;
        public BurnEffect() : base("Burn", "darkorange", 3) { }

        public override string Tick(Entity target)
        {
            return DamageLine(target, PercentOfMax(target, TickPercent), "is scorched by flames for");
        }
    }

    // Bleed effect
    internal class BleedEffect : StatusEffect
    {
        public const int TickPercent = 2;
        private const int ReopenPercent = 2;
        public BleedEffect() : base("Bleed", "red3", 3) { }

        public override string Tick(Entity target)
        {
            return DamageLine(target, PercentOfMax(target, TickPercent), "bleeds for");
        }

        public override string OnHitTaken(Entity target)
        {
            return DamageLine(target, PercentOfMax(target, ReopenPercent), "reopens the wound and loses an extra");
        }
    }

    // Frostbite: lose a turn and some Speed
    internal class FrostbiteEffect : StatusEffect
    {
        private const int SpeedLossPercent = 15;

        public FrostbiteEffect() : base("Frostbite", "deepskyblue1", 1) { }

        public override bool SkipsAction
        {
            get { return true; }
        }

        public override string SkipWord
        {
            get { return "frozen"; }
        }

        public override void OnExpire(Entity target)
        {
            int loss = Math.Max(2, target.Speed * SpeedLossPercent / 100);
            loss = Math.Min(loss, Math.Max(0, target.Speed - 1));
            target.Speed -= loss;
            target.FrostSpeedLost += loss;
        }

        public override string Tick(Entity target)
        {
            return "";
        }

        public override string AppliedMessage(Entity target)
        {
            return $"{target.SafeName} is [{Color}]Frozen[/] and will lose their next action!";
        }
    }

    // Stun: lose a turn
    internal class StunEffect : StatusEffect
    {
        public StunEffect() : base("Stun", "gold1", 1) { }

        public override bool SkipsAction
        {
            get { return true; }
        }

        public override string Tick(Entity target)
        {
            return "";
        }

        public override string AppliedMessage(Entity target)
        {
            return $"{target.SafeName} is [{Color}]Stunned[/] and will lose their next action!";
        }
    }

    // Creates status effects by name
    internal class StatusEffectFactory
    {
        public static StatusEffect Create(string kind)
        {
            if (kind == "Poison") return new PoisonEffect();
            else if (kind == "Burn") return new BurnEffect();
            else if (kind == "Bleed") return new BleedEffect();
            else if (kind == "Frostbite") return new FrostbiteEffect();
            else if (kind == "Stun") return new StunEffect();
            else return null;
        }

        public static string ColorOf(string kind)
        {
            if (kind == "Poison") return "green";
            else if (kind == "Burn") return "darkorange";
            else if (kind == "Bleed") return "red3";
            else if (kind == "Frostbite") return "deepskyblue1";
            else if (kind == "Stun") return "gold1";
            else return "grey";
        }
    }
}
