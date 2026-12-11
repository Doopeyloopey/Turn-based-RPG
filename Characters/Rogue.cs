namespace OOP_final_project.Characters
{
    // Rogue class: lands critical hits more often
    internal class Rogue : Hero
    {
        private const int StabCost = 10;
        private const double StabMultiplier = 1.3;
        private const int StabBleedChance = 30;

        private const int DoubleStrikeCost = 16;
        private const double DoubleStrikeMultiplier = 1.6;

        private const int CriticalStrikeCost = 22;
        private const double CriticalStrikeMultiplier = 2.1;

        private const int RogueBasicCrit = 25;
        private const int RogueSkillCrit = 20;

        public override int BasicCritChance
        {
            get { return RogueBasicCrit; }
        }

        public override int SkillCritChance
        {
            get { return RogueSkillCrit; }
        }

        public Rogue(string name) : base(name, 100, 28, 7, 50, 20) { }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= FirstAdvancementLevel) return new Shadow(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Rogue(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = new List<SkillInfo>();
            menu.Add(new SkillInfo(2, "Stab", StabCost, true, PowerText(StabMultiplier) + " +Bleed"));
            if (Level >= Slot2Level) menu.Add(new SkillInfo(3, "Double Strike", DoubleStrikeCost, true, PowerText(DoubleStrikeMultiplier)));
            if (Level >= Slot3Level) menu.Add(new SkillInfo(4, "Critical Strike", CriticalStrikeCost, true, PowerText(CriticalStrikeMultiplier)));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 2)
            {
                if (SpendMana(StabCost))
                {
                    Strike(target, (int)(AttackPower * StabMultiplier), "performs a Stab for {0} damage!");
                    TryInflictStatus(target, "Bleed", StabBleedChance);
                }
            }
            else if (skillChoice == 3 && Level >= Slot2Level)
            {
                if (SpendMana(DoubleStrikeCost)) Strike(target, (int)(AttackPower * DoubleStrikeMultiplier), "delivers a Double Strike for {0} damage!");
            }
            else if (skillChoice == 4 && Level >= Slot3Level)
            {
                if (SpendMana(CriticalStrikeCost)) Strike(target, (int)(AttackPower * CriticalStrikeMultiplier), "lands a Critical Strike for {0} damage!");
            }
            else
            {
                LastActionResult = "[grey]No such skill.[/]";
            }
        }
    }

    // First advancement of the Rogue
    internal class Shadow : Rogue
    {
        private const int MultiSlashCost = 25;
        private const double MultiSlashMultiplier = 2.4;

        private const int EvasionBoostCost = 12;
        private const int EvasionBoostSpeed = 5;
        private const int EvasionBoostRounds = 3;

        public Shadow(string name) : base(name) { Speed += 6; AttackPower += 5; }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= SecondAdvancementLevel) return new Assassin(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Shadow(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= FirstAdvancementLevel) menu.Add(new SkillInfo(5, "Multi-Slash", MultiSlashCost, true, PowerText(MultiSlashMultiplier)));
            if (Level >= Slot5Level) menu.Add(new SkillInfo(6, "Evasion Boost", EvasionBoostCost, false, $"+{EvasionBoostSpeed} SPD, {EvasionBoostRounds} rounds"));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 5 && Level >= FirstAdvancementLevel)
            {
                if (SpendMana(MultiSlashCost)) Strike(target, (int)(AttackPower * MultiSlashMultiplier), "performs a Multi-Slash for {0} piercing damage!");
            }
            else if (skillChoice == 6 && Level >= Slot5Level)
            {
                if (SpendMana(EvasionBoostCost))
                {
                    ApplyBuff(0, EvasionBoostSpeed, EvasionBoostRounds);
                    LastActionResult = $"{SafeName} gains an Evasion Boost: [cyan]+{EvasionBoostSpeed} Speed for {EvasionBoostRounds} rounds[/]!";
                }
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }

    // Final advancement of the Rogue
    internal class Assassin : Shadow
    {
        private const int SpinAttackCost = 30;
        private const double SpinAttackMultiplier = 2.7;
        private const int FatalStrikeCost = 35;
        private const double FatalStrikeMultiplier = 3.3;

        public Assassin(string name) : base(name) { Speed += 8; AttackPower += 8; }

        public override Hero CreateAdvancedForm()
        {
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Assassin(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= SecondAdvancementLevel) menu.Add(new SkillInfo(7, "Spin Attack", SpinAttackCost, true, PowerText(SpinAttackMultiplier)));
            if (Level >= Slot7Level) menu.Add(new SkillInfo(8, "Fatal Strike", FatalStrikeCost, true, PowerText(FatalStrikeMultiplier)));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 7 && Level >= SecondAdvancementLevel)
            {
                if (SpendMana(SpinAttackCost)) Strike(target, (int)(AttackPower * SpinAttackMultiplier), "executes a Spin Attack for {0} damage!");
            }
            else if (skillChoice == 8 && Level >= Slot7Level)
            {
                if (SpendMana(FatalStrikeCost)) Strike(target, (int)(AttackPower * FatalStrikeMultiplier), "delivers a Fatal Strike for {0} execution damage!");
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }
}
