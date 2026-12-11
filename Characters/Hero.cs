using OOP_final_project.Combat;
using OOP_final_project.Core;
using Spectre.Console;

namespace OOP_final_project.Characters
{
    // Base class of the player: mana, levels, gold, inventory and skills
    internal abstract class Hero : Entity, ICombatAction
    {
        private int mana;
        private int maxMana;

        public int Mana
        {
            get
            {
                if (mana > maxMana) return maxMana;
                return mana;
            }
            set
            {
                if (value < 0) value = 0;
                mana = value;
            }
        }

        public int MaxMana
        {
            get { return maxMana; }
            set
            {
                if (value < 0) value = 0;
                maxMana = value;
            }
        }

        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public int ExpToNext
        {
            get { return Level * 150; }
        }
        public int CurrentStage { get; set; } = 1;
        public int HighestUnlockedArea { get; set; } = 1;

        private int gold = 60;
        private int bankGold = 0;

        public int Gold
        {
            get { return gold; }
            set
            {
                if (value < 0) value = 0;
                gold = value;
            }
        }

        public int BankGold
        {
            get { return bankGold; }
            set
            {
                if (value < 0) value = 0;
                bankGold = value;
            }
        }
        public int WeaponUpgrades { get; set; } = 0;

        public int RestCount { get; set; } = 0;
        public int ExploreCount { get; set; } = 0;
        public int LastTrackedBlock { get; set; } = 1;

        public int Difficulty { get; set; } = 0;

        private List<string> inventory = new List<string>();

        public List<string> Inventory
        {
            get { return inventory; }
            set
            {
                if (value == null) value = new List<string>();
                inventory = value;
            }
        }

        public int TotalCrits { get; private set; } = 0;

        public int BuffDefense { get; private set; } = 0;
        public int BuffSpeed { get; private set; } = 0;
        public int BuffTurns { get; private set; } = 0;

        public const double CritMultiplier = 1.5;

        public const int Slot2Level = 5;
        public const int Slot3Level = 10;
        public const int FirstAdvancementLevel = 20;
        public const int Slot5Level = 25;
        public const int SecondAdvancementLevel = 40;
        public const int Slot7Level = 45;

        private const int MpRegenPercent = 3;
        private const int MinMpRegen = 2;
        private const int MinDefendMp = 4;

        public virtual double BasicAttackMultiplier
        {
            get { return 1.0; }
        }
        public virtual int BasicCritChance
        {
            get { return 15; }
        }
        public virtual int SkillCritChance
        {
            get { return 10; }
        }
        public virtual int DefendMpPercent
        {
            get { return 8; }
        }

        public int RegenManaForRound(bool defended)
        {
            int amount = Math.Max(MinMpRegen, MaxMana * MpRegenPercent / 100);
            if (defended) amount += Math.Max(MinDefendMp, MaxMana * DefendMpPercent / 100);

            int before = Mana;
            Mana = Math.Min(MaxMana, Mana + amount);
            return Mana - before;
        }

        public Hero(string name, int health, int attack, int defense, int mana, int speed)
            : base(name, health, attack, defense, speed)
        {
            Mana = mana;
            MaxMana = mana;
            Inventory.Add("HealthPotion");
        }

        public int CountItem(string key)
        {
            int count = 0;
            foreach (string item in Inventory)
            {
                if (item == key) count++;
            }
            return count;
        }

        public bool AddItem(string key)
        {
            if (CountItem(key) >= ItemFactory.CarryLimit) return false;
            Inventory.Add(key);
            return true;
        }

        public string UseItem(string itemName)
        {
            if (!Inventory.Contains(itemName)) return "[red]Item not found in inventory![/]";

            IConsumable itemToUse = ItemFactory.Create(itemName);
            if (itemToUse == null) return "[red]Unknown item![/]";

            string message = itemToUse.Use(this);
            Inventory.Remove(itemName);
            return message;
        }

        public virtual string WeaponName
        {
            get { return "blade"; }
        }

        public virtual Hero CreateAdvancedForm()
        {
            return null;
        }

        public virtual Hero CreateFreshCopy()
        {
            return null;
        }

        public abstract void ExecuteSkill(Entity target, int skillChoice);
        public abstract List<SkillInfo> GetSkillMenu();

        protected static string PowerText(double multiplier)
        {
            return "x" + multiplier.ToString("0.0");
        }

        protected bool SpendMana(int cost)
        {
            if (Mana < cost)
            {
                LastActionResult = "[red]Not enough MP![/]";
                return false;
            }
            Mana -= cost;
            return true;
        }

        protected void Strike(Entity target, int rawDamage, string template)
        {
            bool crit = CombatManager.Rng.Next(100) < SkillCritChance;
            if (crit)
            {
                rawDamage = (int)(rawDamage * CritMultiplier);
                TotalCrits++;
            }

            int dealt = target.TakeDamage(rawDamage);
            LastActionResult = $"{SafeName} " + string.Format(template, $"[green]{dealt}[/]");
            if (crit) LastActionResult += " [bold yellow]CRITICAL![/]";
        }

        protected void TryInflictStatus(Entity target, string kind, int chancePercent)
        {
            if (!GameConfig.StatusEffectsEnabled) return;
            if (target.Health <= 0) return;
            if (CombatManager.Rng.Next(100) >= chancePercent) return;

            StatusEffect effect = StatusEffectFactory.Create(kind);
            if (effect == null) return;
            LastActionResult += "\n > " + target.AddStatus(effect);
        }

        public void ApplyBuff(int defense, int speed, int turns)
        {
            ClearBuffs();
            DefensePower += defense;
            Speed += speed;
            BuffDefense = defense;
            BuffSpeed = speed;
            BuffTurns = turns;
        }

        public void TickBuffs()
        {
            if (BuffTurns <= 0) return;
            BuffTurns--;
            if (BuffTurns == 0) ClearBuffs();
        }

        public void ClearBuffs()
        {
            DefensePower -= BuffDefense;
            Speed -= BuffSpeed;
            BuffDefense = 0;
            BuffSpeed = 0;
            BuffTurns = 0;
        }

        public void GainExperience(int expAmount)
        {
            GainExperience(expAmount, null);
        }

        public void GainExperience(int expAmount, List<string> notices)
        {
            Experience += expAmount;
            while (Experience >= ExpToNext)
            {
                Experience -= ExpToNext;
                LevelUp(true, notices);
            }
        }

        private void LevelUp(bool announce, List<string> notices)
        {
            Level++;
            MaxHealth += 15;
            Health = MaxHealth;
            MaxMana += 10;
            Mana = MaxMana;
            AttackPower += 3;
            DefensePower += 2;
            Speed += 1;

            if (announce)
            {
                if (notices == null)
                {
                    AnsiConsole.MarkupLine($"\n[bold yellow]★ LEVEL UP! Reached Level {Level}! ★[/]");
                    CheckSkillUnlocks(Level);
                }
                else
                {
                    string unlock = SkillUnlockText(Level);
                    if (unlock != "") notices.Add(unlock);
                }
            }
        }

        private static string SkillUnlockText(int lvl)
        {
            if (lvl == Slot2Level) return "New skill: Skill Slot 2 available!";
            if (lvl == Slot3Level) return "New skill: Skill Slot 3 available!";
            if (lvl == FirstAdvancementLevel) return "Class advancement ready! Skill Slot 4 available!";
            if (lvl == Slot5Level) return "New skill: Skill Slot 5 available!";
            if (lvl == SecondAdvancementLevel) return "Advanced class unlocked! Skill Slot 6 available!";
            if (lvl == Slot7Level) return "Master skill unlocked! Skill Slot 7 available!";
            return "";
        }

        public void SetLevelForTesting(int targetLevel)
        {
            while (Level < targetLevel) LevelUp(false, null);
            Experience = 0;
        }

        private void CheckSkillUnlocks(int lvl)
        {
            if (lvl == Slot2Level) AnsiConsole.MarkupLine("[bold green]NEW SKILL UNLOCKED:[/] Skill Slot 2 available!");
            else if (lvl == Slot3Level) AnsiConsole.MarkupLine("[bold green]NEW SKILL UNLOCKED:[/] Skill Slot 3 available!");
            else if (lvl == FirstAdvancementLevel) AnsiConsole.MarkupLine("[bold green]CLASS ADVANCEMENT:[/] your hero is ready to advance! Skill Slot 4 available!");
            else if (lvl == Slot5Level) AnsiConsole.MarkupLine("[bold green]NEW SKILL UNLOCKED:[/] Skill Slot 5 available!");
            else if (lvl == SecondAdvancementLevel) AnsiConsole.MarkupLine("[bold green]ADVANCED CLASS UNLOCK:[/] Skill Slot 6 available!");
            else if (lvl == Slot7Level) AnsiConsole.MarkupLine("[bold green]MASTER SKILL UNLOCKED:[/] Skill Slot 7 available!");
        }
    }
}
