namespace OOP_final_project.Characters
{
    // Mage class: weak attacks, strong skills
    internal class Mage : Hero
    {
        private const int FireBoltCost = 18;
        private const double FireBoltMultiplier = 1.3;

        private const int MagicBurstCost = 25;
        private const double MagicBurstMultiplier = 1.6;

        private const int FireballCost = 35;
        private const double FireballMultiplier = 2.0;
        private const int FireballBurnChance = 35;

        private const double BasicMultiplier = 0.7;
        private const int DefendMpPercentOfMage = 20;

        public override double BasicAttackMultiplier
        {
            get { return BasicMultiplier; }
        }

        public override int DefendMpPercent
        {
            get { return DefendMpPercentOfMage; }
        }

        public override string WeaponName
        {
            get { return "staff"; }
        }

        public Mage(string name) : base(name, 90, 35, 5, 90, 12) { }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= FirstAdvancementLevel) return new Sorcerer(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Mage(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = new List<SkillInfo>();
            menu.Add(new SkillInfo(2, "Fire Bolt", FireBoltCost, true, PowerText(FireBoltMultiplier)));
            if (Level >= Slot2Level) menu.Add(new SkillInfo(3, "Magic Burst", MagicBurstCost, true, PowerText(MagicBurstMultiplier)));
            if (Level >= Slot3Level) menu.Add(new SkillInfo(4, "Fireball", FireballCost, true, PowerText(FireballMultiplier) + " +Burn"));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 2)
            {
                if (SpendMana(FireBoltCost)) Strike(target, (int)(AttackPower * FireBoltMultiplier), "casts Fire Bolt for {0} damage!");
            }
            else if (skillChoice == 3 && Level >= Slot2Level)
            {
                if (SpendMana(MagicBurstCost)) Strike(target, (int)(AttackPower * MagicBurstMultiplier), "unleashes Magic Burst for {0} damage!");
            }
            else if (skillChoice == 4 && Level >= Slot3Level)
            {
                if (SpendMana(FireballCost))
                {
                    Strike(target, (int)(AttackPower * FireballMultiplier), "casts Fireball for {0} damage!");
                    TryInflictStatus(target, "Burn", FireballBurnChance);
                }
            }
            else
            {
                LastActionResult = "[grey]No such skill.[/]";
            }
        }
    }

    // First advancement of the Mage
    internal class Sorcerer : Mage
    {
        private const int LightningStrikeCost = 25;
        private const double LightningStrikeMultiplier = 2.3;

        private const int IceShieldCost = 15;
        private const int IceShieldDefense = 6;
        private const int IceShieldRounds = 3;

        public Sorcerer(string name) : base(name) { MaxMana += 30; Mana = MaxMana; AttackPower += 6; }

        public override Hero CreateAdvancedForm()
        {
            if (Level >= SecondAdvancementLevel) return new Wizard(Name);
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Sorcerer(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= FirstAdvancementLevel) menu.Add(new SkillInfo(5, "Lightning Strike", LightningStrikeCost, true, PowerText(LightningStrikeMultiplier)));
            if (Level >= Slot5Level) menu.Add(new SkillInfo(6, "Ice Shield", IceShieldCost, false, $"+{IceShieldDefense} DEF, {IceShieldRounds} rounds"));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 5 && Level >= FirstAdvancementLevel)
            {
                if (SpendMana(LightningStrikeCost)) Strike(target, (int)(AttackPower * LightningStrikeMultiplier), "casts Lightning Strike for {0} damage!");
            }
            else if (skillChoice == 6 && Level >= Slot5Level)
            {
                if (SpendMana(IceShieldCost))
                {
                    ApplyBuff(IceShieldDefense, 0, IceShieldRounds);
                    LastActionResult = $"{SafeName} raises an Ice Shield: [cyan]+{IceShieldDefense} DEF for {IceShieldRounds} rounds[/]!";
                }
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }

    // Final advancement of the Mage
    internal class Wizard : Sorcerer
    {
        private const int ArcaneStrikeCost = 40;
        private const double ArcaneStrikeMultiplier = 2.8;
        private const int MeteorCost = 60;
        private const double MeteorMultiplier = 3.5;

        public Wizard(string name) : base(name) { MaxMana += 40; Mana = MaxMana; AttackPower += 10; }

        public override Hero CreateAdvancedForm()
        {
            return null;
        }

        public override Hero CreateFreshCopy()
        {
            return new Wizard(Name);
        }

        public override List<SkillInfo> GetSkillMenu()
        {
            List<SkillInfo> menu = base.GetSkillMenu();
            if (Level >= SecondAdvancementLevel) menu.Add(new SkillInfo(7, "Arcane Strike", ArcaneStrikeCost, true, PowerText(ArcaneStrikeMultiplier)));
            if (Level >= Slot7Level) menu.Add(new SkillInfo(8, "Meteor", MeteorCost, true, PowerText(MeteorMultiplier)));
            return menu;
        }

        public override void ExecuteSkill(Entity target, int skillChoice)
        {
            if (skillChoice == 7 && Level >= SecondAdvancementLevel)
            {
                if (SpendMana(ArcaneStrikeCost)) Strike(target, (int)(AttackPower * ArcaneStrikeMultiplier), "casts Arcane Strike for {0} damage!");
            }
            else if (skillChoice == 8 && Level >= Slot7Level)
            {
                if (SpendMana(MeteorCost)) Strike(target, (int)(AttackPower * MeteorMultiplier), "calls down a Meteor for massive {0} damage!");
            }
            else base.ExecuteSkill(target, skillChoice);
        }
    }
}
