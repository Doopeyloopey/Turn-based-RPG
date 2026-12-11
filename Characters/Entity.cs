using OOP_final_project.Combat;
using Spectre.Console;

namespace OOP_final_project.Characters
{
    // Base class of every fighter: stats, status effects and damage
    internal abstract class Entity
    {
        public string Name { get; set; }
        public string SafeName
        {
            get
            {
                if (Name == null) return "";
                return Markup.Escape(Name);
            }
        }

        private int health;
        private int maxHealth;

        public int Health
        {
            get
            {
                if (health > maxHealth) return maxHealth;
                return health;
            }
            set
            {
                if (value < 0) value = 0;
                health = value;
            }
        }

        public int MaxHealth
        {
            get { return maxHealth; }
            set
            {
                if (value < 1) value = 1;
                maxHealth = value;
            }
        }

        public int AttackPower { get; set; }
        public int DefensePower { get; set; }
        public int Speed { get; set; }

        public bool IsDefending { get; set; } = false;
        public string LastActionResult { get; set; } = "";

        public List<StatusEffect> StatusEffects { get; } = new List<StatusEffect>();

        public virtual int StatusDamagePercent
        {
            get { return 100; }
        }

        private const double DodgePerSpeed = 0.4;
        private const int MaxDodgeChance = 15;

        public int DodgeChance
        {
            get
            {
                int chance = (int)(Speed * DodgePerSpeed);
                if (chance > MaxDodgeChance) chance = MaxDodgeChance;
                if (chance < 0) chance = 0;
                return chance;
            }
        }

        public bool RollDodge(Random rng)
        {
            return DodgeChance > 0 && rng.Next(100) < DodgeChance;
        }

        public Entity(string name, int health, int attack, int defense, int speed)
        {
            Name = name;
            Health = health;
            MaxHealth = health;
            AttackPower = attack;
            DefensePower = defense;
            Speed = speed;
        }

        public string AddStatus(StatusEffect effect)
        {
            foreach (StatusEffect existing in StatusEffects)
            {
                if (existing.GetType() == effect.GetType())
                {
                    if (existing.SkipsAction) return $"{SafeName} is already under [{existing.Color}]{existing.Name}[/]!";
                    existing.Turns = Math.Max(existing.Turns, effect.Turns);
                    return $"{SafeName}'s [{existing.Color}]{existing.Name}[/] is renewed for {existing.Turns} rounds!";
                }
            }

            effect.OnApply(this);
            StatusEffects.Add(effect);
            return effect.AppliedMessage(this);
        }

        public string ProcessStatusEffects()
        {
            if (StatusEffects.Count == 0) return "";

            List<string> lines = new List<string>();
            foreach (StatusEffect effect in new List<StatusEffect>(StatusEffects))
            {
                if (effect.SkipsAction) continue;
                lines.Add(effect.Tick(this));
                effect.Turns--;

                if (effect.Turns <= 0 || Health <= 0)
                {
                    effect.OnExpire(this);
                    StatusEffects.Remove(effect);
                    if (Health > 0) lines.Add($"[grey]{effect.Name} wore off.[/]");
                }
                if (Health <= 0) break;
            }
            return string.Join("\n > ", lines);
        }

        public string TriggerHitEffects()
        {
            List<string> lines = new List<string>();
            foreach (StatusEffect effect in StatusEffects)
            {
                string text = effect.OnHitTaken(this);
                if (text != "") lines.Add(text);
            }
            return string.Join("\n > ", lines);
        }

        public StatusEffect SkippingEffect
        {
            get
            {
                foreach (StatusEffect effect in StatusEffects)
                {
                    if (effect.SkipsAction) return effect;
                }
                return null;
            }
        }

        public bool IsStunned
        {
            get { return SkippingEffect != null; }
        }

        public bool ConsumeStun()
        {
            for (int i = 0; i < StatusEffects.Count; i++)
            {
                if (StatusEffects[i].SkipsAction)
                {
                    StatusEffects[i].OnExpire(this);
                    StatusEffects.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public int FrostSpeedLost { get; set; } = 0;

        public void ClearStatusEffects()
        {
            foreach (StatusEffect effect in StatusEffects) effect.OnExpire(this);
            StatusEffects.Clear();
            Speed += FrostSpeedLost;
            FrostSpeedLost = 0;
        }

        public int TakeTrueDamage(int amount)
        {
            int dealt = Math.Max(1, amount);
            Health -= dealt;
            return dealt;
        }

        public virtual int TakeDamage(int incomingDamage)
        {
            double mitigationRatio = (double)DefensePower / (DefensePower + 40.0);
            if (IsDefending) mitigationRatio += 0.15;

            int mitigatedDamage = (int)(incomingDamage * (1.0 - Math.Min(0.75, mitigationRatio)));
            int netDamage = Math.Max(3, mitigatedDamage);

            Health -= netDamage;

            return netDamage;
        }
    }
}
