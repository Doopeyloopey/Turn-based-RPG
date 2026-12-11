namespace OOP_final_project.Characters
{
    // Describes one skill
    internal class SkillInfo
    {
        public int Id { get; }
        public string Name { get; }
        public int MpCost { get; }
        public bool IsAttack { get; }
        public string Power { get; }

        public SkillInfo(int id, string name, int mpCost, bool isAttack, string power)
        {
            Id = id;
            Name = name;
            MpCost = mpCost;
            IsAttack = isAttack;
            Power = power;
        }
    }

    // Actions a hero can do in battle
    internal interface ICombatAction
    {
        void ExecuteSkill(Entity target, int skillChoice);
        List<SkillInfo> GetSkillMenu();
    }

    // An item that can be used
    internal interface IConsumable
    {
        string Use(Hero target);
        string WhyNotUsable(Hero target);
    }
}
