namespace OOP_final_project.Combat
{
    // Records the numbers of one battle
    internal class CombatStats
    {
        public int DamageDealt { get; set; }
        public int DamageTaken { get; set; }
        public int SkillsUsed { get; set; }
        public int ItemsUsed { get; set; }
        public int Crits { get; set; }
        public int Dodges { get; set; }
        public int RemainingHealth { get; set; }
        public int MaxHealth { get; set; }
        public int RemainingMana { get; set; }
        public int MaxMana { get; set; }

        public string ToLogText()
        {
            return $"Dealt {DamageDealt}, Taken {DamageTaken}, Crits {Crits}, Dodges {Dodges}, Skills {SkillsUsed}, Items {ItemsUsed}, HP left {RemainingHealth}/{MaxHealth}, MP left {RemainingMana}/{MaxMana}";
        }
    }
}
