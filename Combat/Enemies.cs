using OOP_final_project.Characters;
using OOP_final_project.Core;

namespace OOP_final_project.Combat
{
    // Base class of all enemies
    internal abstract class Enemy : Entity
    {
        public int ExpReward { get; set; }
        public int GoldReward { get; set; }

        public string InflictsStatus { get; set; }
        public int StatusChance { get; set; }

        private const int StatusDamagePercentOfEnemy = 50;
        public override int StatusDamagePercent
        {
            get { return StatusDamagePercentOfEnemy; }
        }

        public Enemy(string name, int h, int a, int d, int s, int e, int gold) : base(name, h, a, d, s)
        {
            ExpReward = e;
            GoldReward = gold;
            InflictsStatus = "None";
            StatusChance = 0;
        }

        public abstract int PerformAITurn(Entity p);

        private static readonly int[] PowerAttackChance = { 0, 12, 20 };
        private static readonly int[] GuardStrikeChance = { 0, 8, 12 };
        private static readonly int[] EnrageBonusPercent = { 0, 20, 30 };
        private const int EnrageHpPercent = 40;
        private const double PowerAttackMultiplier = 1.5;
        private const double GuardStrikeMultiplier = 0.6;
        private const double ChargeHitMultiplier = 0.5;
        private const double HeavyAttackMultiplier = 2.5;
        private const int ChargeEveryTurns = 3;

        public bool IsBoss { get; set; }

        private int turnsTaken = 0;
        private bool charging = false;

        public int TakeTurn(Entity p)
        {
            IsDefending = false;

            int level = GameConfig.DifficultyIndex;
            if (level == 0) return PerformAITurn(p);

            double multiplier = 1.0;
            bool boosted = false;
            string prefix = "";
            string suffix = "";

            if (IsBoss)
            {
                if (charging)
                {
                    charging = false;
                    multiplier = multiplier * HeavyAttackMultiplier;
                    boosted = true;
                    prefix = "CHARGED ATTACK! ";
                }
                else
                {
                    turnsTaken++;
                    if (level == 2 && turnsTaken % ChargeEveryTurns == 0)
                    {
                        charging = true;
                        multiplier = ChargeHitMultiplier;
                        boosted = true;
                        prefix = "CHARGING! ";
                        suffix = " It is gathering power for a heavy attack!";
                    }
                }

                if (Health * 100 < MaxHealth * EnrageHpPercent)
                {
                    multiplier = multiplier * (1.0 + EnrageBonusPercent[level] / 100.0);
                    boosted = true;
                    suffix = suffix + " It is enraged!";
                }
            }
            else
            {
                int roll = CombatManager.Rng.Next(100);
                if (roll < GuardStrikeChance[level])
                {
                    IsDefending = true;
                    multiplier = GuardStrikeMultiplier;
                    boosted = true;
                    prefix = "GUARDED STRIKE! ";
                }
                else if (roll < GuardStrikeChance[level] + PowerAttackChance[level])
                {
                    multiplier = PowerAttackMultiplier;
                    boosted = true;
                    prefix = "POWER ATTACK! ";
                }
            }

            int raw = PerformAITurn(p);
            if (boosted)
            {
                int newDamage = (int)(raw * multiplier);
                LastActionResult = prefix + ScaleDamageText(LastActionResult, raw, newDamage) + suffix;
                raw = newDamage;
            }
            return raw;
        }

        private static string ScaleDamageText(string text, int oldDamage, int newDamage)
        {
            string oldPart = $"for {oldDamage} damage";
            if (text.Contains(oldPart)) return text.Replace(oldPart, $"for {newDamage} damage");
            return text;
        }

        public static string DescribeAi(int difficultyIndex)
        {
            if (difficultyIndex == 0) return "Enemies always use their basic attack.";
            if (difficultyIndex == 1)
                return $"Enemies may power attack ({PowerAttackChance[1]}%) or guard strike ({GuardStrikeChance[1]}%); bosses enrage below {EnrageHpPercent}% HP.";
            return $"Power attack {PowerAttackChance[2]}% / guard strike {GuardStrikeChance[2]}%; bosses enrage and charge every {ChargeEveryTurns} turns (weak hit, then a x{HeavyAttackMultiplier:0.0} heavy attack).";
        }

        public StatusEffect RollStatus(Random rng, bool playerDefending)
        {
            if (!GameConfig.StatusEffectsEnabled || InflictsStatus == "None") return null;

            int chance = StatusChance;
            if (playerDefending) chance = StatusChance / 2;
            if (rng.Next(100) >= chance) return null;

            return StatusEffectFactory.Create(InflictsStatus);
        }

        public string DescribeStatus()
        {
            if (InflictsStatus == "None") return "-";
            string color = StatusEffectFactory.ColorOf(InflictsStatus);
            return $"[{color}]{InflictsStatus} {StatusChance}%[/]";
        }
    }

    // Forest enemies
    internal class ForestSlime : Enemy
    {
        public ForestSlime(int localStage) : base($"Forest Slime ({localStage})", 50 + (localStage * 6), 12 + (localStage * 1), 4, 8, 9 * localStage, 10)
        {
            InflictsStatus = "Poison";
            StatusChance = 20;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 0.9);
            LastActionResult = $"{Name} oozes and rams for {d} damage!";
            return d;
        }
    }

    internal class ForestGoblin : Enemy
    {
        public ForestGoblin(int localStage) : base($"Forest Goblin ({localStage})", 65 + (localStage * 7), 16 + (localStage * 1), 6, 15, 12 * localStage, 15)
        {
            InflictsStatus = "Poison";
            StatusChance = 15;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} stabs with a rusted dagger for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class GoblinKingBoss : Enemy
    {
        public GoblinKingBoss() : base("Goblin King (Mid-Boss)", 250, 22, 14, 12, 108, 90)
        {
            IsBoss = true;
            InflictsStatus = "Stun";
            StatusChance = 10;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.3);
            LastActionResult = $"{Name} swings a heavy spiked club for {d} damage!";
            return d;
        }
    }

    internal class ForestOrc : Enemy
    {
        public ForestOrc(int localStage) : base($"Forest Orc ({localStage})", 90 + (localStage * 9), 20 + (localStage * 1), 10, 10, 21 * localStage, 25) { }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} executes a brute chop for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class ForestOgre : Enemy
    {
        public ForestOgre(int localStage) : base($"Forest Ogre ({localStage})", 120 + (localStage * 11), 22 + (localStage * 1), 12, 8, 27 * localStage, 35) { }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.4);
            LastActionResult = $"{Name} smashes ground for {d} damage!";
            return d;
        }
    }

    internal class OgreKingBoss : Enemy
    {
        public OgreKingBoss() : base("Ogre King (Area 1 Boss)", 400, 25, 22, 10, 210, 180)
        {
            IsBoss = true;
            InflictsStatus = "Stun";
            StatusChance = 12;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.6);
            LastActionResult = $"{Name} unleashes devastating tremor for {d} damage!";
            return d;
        }
    }

    // Caves enemies
    internal class CaveBat : Enemy
    {
        public CaveBat(int localStage) : base($"Cave Bat ({localStage})", 110 + (localStage * 10), 24 + (localStage * 1), 12, 24, 36 * localStage, 40)
        {
            InflictsStatus = "Bleed";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} swoops down with sonic screech for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class CaveSpider : Enemy
    {
        public CaveSpider(int localStage) : base($"Cave Spider ({localStage})", 130 + (localStage * 11), 26 + (localStage * 1), 14, 20, 42 * localStage, 45)
        {
            InflictsStatus = "Bleed";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.2);
            LastActionResult = $"{Name} injects venom bite for {d} damage!";
            return d;
        }
    }

    internal class SpiderQueenBoss : Enemy
    {
        public SpiderQueenBoss() : base("Spider Queen (Mid-Boss)", 600, 30, 28, 18, 390, 250)
        {
            IsBoss = true;
            InflictsStatus = "Poison";
            StatusChance = 40;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.5);
            LastActionResult = $"{Name} weaves web wrap for {d} damage!";
            return d;
        }
    }

    internal class CaveTroll : Enemy
    {
        public CaveTroll(int localStage) : base($"Cave Troll ({localStage})", 160 + (localStage * 13), 28 + (localStage * 1), 20, 12, 54 * localStage, 60) { }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} bashes with stone pillar for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class RockGolem : Enemy
    {
        public RockGolem(int localStage) : base($"Rock Golem ({localStage})", 200 + (localStage * 15), 30 + (localStage * 1), 30, 8, 66 * localStage, 75) { }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.3);
            LastActionResult = $"{Name} hurls boulder strike for {d} damage!";
            return d;
        }
    }

    internal class GargoyleLordBoss : Enemy
    {
        public GargoyleLordBoss() : base("Gargoyle Lord (Area 2 Boss)", 850, 35, 42, 16, 570, 450)
        {
            IsBoss = true;
            InflictsStatus = "Stun";
            StatusChance = 12;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.7);
            LastActionResult = $"{Name} casts petrifying dive bomb for {d} damage!";
            return d;
        }
    }

    // Tundra enemies
    internal class TundraWolf : Enemy
    {
        public TundraWolf(int localStage) : base($"Tundra Wolf ({localStage})", 220 + (localStage * 14), 32 + (localStage * 1), 22, 26, 84 * localStage, 90)
        {
            InflictsStatus = "Bleed";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} tears with frost bite for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class FrostImp : Enemy
    {
        public FrostImp(int localStage) : base($"Frost Imp ({localStage})", 200 + (localStage * 13), 34 + (localStage * 1), 18, 28, 90 * localStage, 100)
        {
            InflictsStatus = "Frostbite";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.25);
            LastActionResult = $"{Name} hurls icicle spear for {d} damage!";
            return d;
        }
    }

    internal class AlphaFrostfangBoss : Enemy
    {
        public AlphaFrostfangBoss() : base("Alpha Frostfang (Mid-Boss)", 1100, 40, 48, 22, 780, 550)
        {
            IsBoss = true;
            InflictsStatus = "Bleed";
            StatusChance = 40;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.8);
            LastActionResult = $"{Name} unleashes blizzard howl for {d} damage!";
            return d;
        }
    }

    internal class IceDrake : Enemy
    {
        public IceDrake(int localStage) : base($"Ice Drake ({localStage})", 280 + (localStage * 16), 36 + (localStage * 1), 35, 20, 108 * localStage, 130)
        {
            InflictsStatus = "Frostbite";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} breathes freezing mist for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class BlizzardYeti : Enemy
    {
        public BlizzardYeti(int localStage) : base($"Blizzard Yeti ({localStage})", 340 + (localStage * 18), 38 + (localStage * 1), 40, 15, 126 * localStage, 150)
        {
            InflictsStatus = "Frostbite";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.4);
            LastActionResult = $"{Name} slams avalanche punch for {d} damage!";
            return d;
        }
    }

    internal class FrostGiantMonarchBoss : Enemy
    {
        public FrostGiantMonarchBoss() : base("Frost Giant Monarch (Area 3 Boss)", 1500, 45, 60, 14, 1080, 800)
        {
            IsBoss = true;
            InflictsStatus = "Frostbite";
            StatusChance = 40;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.9);
            LastActionResult = $"{Name} casts absolute zero core for {d} damage!";
            return d;
        }
    }

    // Desert enemies
    internal class SandViper : Enemy
    {
        public SandViper(int localStage) : base($"Sand Viper ({localStage})", 350 + (localStage * 18), 40 + (localStage * 1), 38, 32, 150 * localStage, 180)
        {
            InflictsStatus = "Poison";
            StatusChance = 30;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} strikes swiftly with toxic fang for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class DuneScorpion : Enemy
    {
        public DuneScorpion(int localStage) : base($"Dune Scorpion ({localStage})", 400 + (localStage * 20), 42 + (localStage * 1), 45, 25, 168 * localStage, 200)
        {
            InflictsStatus = "Poison";
            StatusChance = 30;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.3);
            LastActionResult = $"{Name} stings with barbed tail for {d} damage!";
            return d;
        }
    }

    internal class SandstormLeviathanBoss : Enemy
    {
        public SandstormLeviathanBoss() : base("Sandstorm Leviathan (Mid-Boss)", 1750, 48, 70, 20, 1440, 950)
        {
            IsBoss = true;
            InflictsStatus = "Stun";
            StatusChance = 12;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 2.0);
            LastActionResult = $"{Name} generates crushing sand vortex for {d} damage!";
            return d;
        }
    }

    internal class TombMummy : Enemy
    {
        public TombMummy(int localStage) : base($"Tomb Mummy ({localStage})", 480 + (localStage * 22), 44 + (localStage * 1), 50, 18, 192 * localStage, 230) { }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} curses with decayed touch for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class AnubisWarrior : Enemy
    {
        public AnubisWarrior(int localStage) : base($"Anubis Warrior ({localStage})", 550 + (localStage * 24), 46 + (localStage * 1), 60, 24, 216 * localStage, 260) { }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.45);
            LastActionResult = $"{Name} swings judgement blade for {d} damage!";
            return d;
        }
    }

    internal class PharaohLichBoss : Enemy
    {
        public PharaohLichBoss() : base("Pharaoh Lich (Area 4 Boss)", 2200, 52, 80, 22, 1920, 1300)
        {
            IsBoss = true;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 2.2);
            LastActionResult = $"{Name} casts soul-ripping curse for {d} damage!";
            return d;
        }
    }

    // Volcanic enemies
    internal class CinderImp : Enemy
    {
        public CinderImp(int localStage) : base($"Cinder Imp ({localStage})", 580 + (localStage * 25), 48 + (localStage * 1), 55, 35, 270 * localStage, 320)
        {
            InflictsStatus = "Burn";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} hurls plasma fire for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class MagmaSlime : Enemy
    {
        public MagmaSlime(int localStage) : base($"Magma Slime ({localStage})", 680 + (localStage * 28), 50 + (localStage * 1), 65, 20, 300 * localStage, 350)
        {
            InflictsStatus = "Burn";
            StatusChance = 25;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.35);
            LastActionResult = $"{Name} splashes boiling lava for {d} damage!";
            return d;
        }
    }

    internal class FurnaceBalrogBoss : Enemy
    {
        public FurnaceBalrogBoss() : base("Furnace Balrog (Mid-Boss)", 2600, 58, 78, 25, 2700, 1800)
        {
            IsBoss = true;
            InflictsStatus = "Burn";
            StatusChance = 40;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 2.3);
            LastActionResult = $"{Name} swings whip of endless flame for {d} damage!";
            return d;
        }
    }

    internal class BrimstoneKnight : Enemy
    {
        public BrimstoneKnight(int localStage) : base($"Brimstone Knight ({localStage})", 750 + (localStage * 30), 52 + (localStage * 1), 85, 28, 360 * localStage, 420)
        {
            InflictsStatus = "Burn";
            StatusChance = 20;
        }
        public override int PerformAITurn(Entity p)
        {
            LastActionResult = $"{Name} slashes with hellfire greatsword for {AttackPower} damage!";
            return AttackPower;
        }
    }

    internal class InfernalWyvern : Enemy
    {
        public InfernalWyvern(int localStage) : base($"Infernal Wyvern ({localStage})", 850 + (localStage * 33), 55 + (localStage * 1), 90, 35, 420 * localStage, 500)
        {
            InflictsStatus = "Burn";
            StatusChance = 30;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 1.5);
            LastActionResult = $"{Name} dives with scorched talons for {d} damage!";
            return d;
        }
    }

    internal class InfernalArchDragonBoss : Enemy
    {
        public InfernalArchDragonBoss() : base("Infernal Arch-Dragon (Final Boss)", 4000, 65, 95, 30, 6000, 3000)
        {
            IsBoss = true;
            InflictsStatus = "Burn";
            StatusChance = 45;
        }
        public override int PerformAITurn(Entity p)
        {
            int d = (int)(AttackPower * 2.7);
            LastActionResult = $"{Name} unleashes apocalyptic hellfire for {d} damage!";
            return d;
        }
    }
}
