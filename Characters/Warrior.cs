namespace OOP_final_project.Characters
{
    // Warrior class: stronger basic attack
    internal class Warrior : Hero
    {
        private const int SlashCost = 8;
        private const double SlashMultiplier = 1.3;
        private const int SlashLevelBonus = 2;

        private const int ShieldBashCost = 12;
        private const double ShieldBashMultiplier = 1.6;
        private const int ShieldBashLevelBonus = 3;
        private const int ShieldBashStunChance = 15;

        private const int HeavyStrikeCost = 20;
        private const double HeavyStrikeMultiplier = 2.0;
        private const int HeavyStrikeLevelBonus = 4;

        private const double BasicMultiplier = 1.1;

        public override double BasicAttackMultiplier
        {
            get { return BasicMultiplier; }
        }

        public Warrior(string name) : base(name, 125, 22, 11, 30, 10) { }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= FirstAdvancementLevel) return new Knight(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Warrior(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = new List<SkillInfo>();
            menu.Add(new SkillInfo(2, "Slash", SlashCost, true, PowerText(SlashMultiplier)));
            if (Level >= Slot2Level) menu.Add(new SkillInfo(3, "Shield Bash", ShieldBashCost, true, PowerText(ShieldBashMultiplier) + " +Stun"));
            if (Level >= Slot3Level) menu.Add(new SkillInfo(4, "Heavy Strike", HeavyStrikeCost, true, PowerText(HeavyStrikeMultiplier)));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 2)
            {
                if (SpendMana(SlashCost)) Strike(target, (int)(AttackPower * SlashMultiplier) + (Level * SlashLevelBonus), "uses Slash for {0} damage!");
            }
            else if (skillChoice == 3 && Level >= Slot2Level)
            {
                if (SpendMana(ShieldBashCost))
                {
                    Strike(target, (int)(AttackPower * ShieldBashMultiplier) + (Level * ShieldBashLevelBonus), "uses Shield Bash for {0} damage!");
                    TryInflictStatus(target, "Stun", ShieldBashStunChance);
                }
            }
            else if (skillChoice == 4 && Level >= Slot3Level)
            {
                if (SpendMana(HeavyStrikeCost)) Strike(target, (int)(AttackPower * HeavyStrikeMultiplier) + (Level * HeavyStrikeLevelBonus), "executes a Heavy Strike for {0} damage!");
            }
            else
            {
                LastActionResult = "[grey]No such skill.[/]";
            }
        }
    }

    // First advancement of the Warrior
    internal class Knight : Warrior
    {
        private const int HolyStrikeCost = 25;
        private const double HolyStrikeMultiplier = 2.4;

        private const int DefensiveStanceCost = 15;
        private const int DefensiveStanceDefense = 8;
        private const int DefensiveStanceRounds = 3;

        public Knight(string name) : base(name) { MaxHealth += 20; AttackPower += 4; DefensePower += 3; }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= SecondAdvancementLevel) return new Warlord(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Knight(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= FirstAdvancementLevel) menu.Add(new SkillInfo(5, "Holy Strike", HolyStrikeCost, true, PowerText(HolyStrikeMultiplier)));
            if (Level >= Slot5Level) menu.Add(new SkillInfo(6, "Defensive Stance", DefensiveStanceCost, false, $"+{DefensiveStanceDefense} DEF, {DefensiveStanceRounds} rounds"));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 5 && Level >= FirstAdvancementLevel)
            {
                if (SpendMana(HolyStrikeCost)) Strike(target, (int)(AttackPower * HolyStrikeMultiplier), "executes Holy Strike for {0} radiant damage!");
            }
            else if (skillChoice == 6 && Level >= Slot5Level)
            {
                if (SpendMana(DefensiveStanceCost))
                {
                    ApplyBuff(DefensiveStanceDefense, 0, DefensiveStanceRounds);
                    LastActionResult = $"{SafeName} enters a Defensive Stance: [cyan]+{DefensiveStanceDefense} DEF for {DefensiveStanceRounds} rounds[/]!";
                }
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }

    // Final advancement of the Warrior
    internal class Warlord : Knight
    {
        private const int EarthquakeStrikeCost = 30;
        private const double EarthquakeStrikeMultiplier = 2.7;
        private const int PowerStrikeCost = 35;
        private const double PowerStrikeMultiplier = 3.2;

        public Warlord(string name) : base(name) { MaxHealth += 30; AttackPower += 6; DefensePower += 4; }

        public override Hero CreateAdvancedForm()
        {
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Warlord(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= SecondAdvancementLevel) menu.Add(new SkillInfo(7, "Earthquake Strike", EarthquakeStrikeCost, true, PowerText(EarthquakeStrikeMultiplier)));
            if (Level >= Slot7Level) menu.Add(new SkillInfo(8, "Power Strike", PowerStrikeCost, true, PowerText(PowerStrikeMultiplier)));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 7 && Level >= SecondAdvancementLevel)
            {
                if (SpendMana(EarthquakeStrikeCost)) Strike(target, (int)(AttackPower * EarthquakeStrikeMultiplier), "slams with Earthquake Strike for {0} damage!");
            }
            else if (skillChoice == 8 && Level >= Slot7Level)
            {
                if (SpendMana(PowerStrikeCost)) Strike(target, (int)(AttackPower * PowerStrikeMultiplier), "delivers a Power Strike finisher for {0} damage!");
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }
}
