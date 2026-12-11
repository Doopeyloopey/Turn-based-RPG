using OOP_final_project.Characters;

namespace OOP_final_project.Combat
{
    // Restores HP
    internal class HealthPotion : IConsumable
    {
        private string name;
        private int amount;

        public HealthPotion(string name, int amount)
        {
            this.name = name;
            this.amount = amount;
        }

        public string WhyNotUsable(Hero target)
        {
            if (target.Health >= target.MaxHealth) return "HP is already full - the potion would be wasted.";
            return "";
        }

        public string Use(Hero target)
        {
            int before = target.Health;
            target.Health = Math.Min(target.MaxHealth, target.Health + amount);
            int healed = target.Health - before;
            return $"{target.SafeName} used a {name} and recovered [green]+{healed}[/] HP!";
        }
    }

    // Restores MP
    internal class ManaPotion : IConsumable
    {
        private string name;
        private int amount;

        public ManaPotion(string name, int amount)
        {
            this.name = name;
            this.amount = amount;
        }

        public string WhyNotUsable(Hero target)
        {
            if (target.Mana >= target.MaxMana) return "MP is already full - the potion would be wasted.";
            return "";
        }

        public string Use(Hero target)
        {
            int before = target.Mana;
            target.Mana = Math.Min(target.MaxMana, target.Mana + amount);
            int restored = target.Mana - before;
            return $"{target.SafeName} used a {name} and recovered [blue]+{restored}[/] MP!";
        }
    }

    // Removes status effects
    internal class AntidotePotion : IConsumable
    {
        private string name;

        public AntidotePotion(string name)
        {
            this.name = name;
        }

        public string WhyNotUsable(Hero target)
        {
            if (target.StatusEffects.Count == 0) return "You have no status effects to clear.";
            return "";
        }

        public string Use(Hero target)
        {
            if (target.StatusEffects.Count == 0) return $"{target.SafeName} used a {name}, but there was nothing to cleanse.";

            List<string> cleansed = new List<string>();
            foreach (StatusEffect effect in target.StatusEffects)
            {
                cleansed.Add($"[{effect.Color}]{effect.Name}[/]");
            }

            target.ClearStatusEffects();
            return $"{target.SafeName} used a {name} and cleansed {string.Join(", ", cleansed)}!";
        }
    }

    // Information about one item
    internal class ItemDefinition
    {
        public string Key { get; }
        public string Name { get; }
        public string Kind { get; }
        public int Amount { get; }
        public int Price { get; }
        public int ShopArea { get; }

        public ItemDefinition(string key, string name, string kind, int amount, int price, int shopArea)
        {
            Key = key;
            Name = name;
            Kind = kind;
            Amount = amount;
            Price = price;
            ShopArea = shopArea;
        }

        public string Description
        {
            get
            {
                if (Kind == ItemFactory.KindHealth) return $"Restores {Amount} HP";
                if (Kind == ItemFactory.KindMana) return $"Restores {Amount} MP";
                return "Removes all status effects";
            }
        }
    }

    // Creates items by name
    internal class ItemFactory
    {
        public const int CarryLimit = 10;

        public const string KindHealth = "Health";
        public const string KindMana = "Mana";
        public const string KindAntidote = "Antidote";

        public static readonly ItemDefinition[] All = new ItemDefinition[]
        {
            new ItemDefinition("HealthPotion", "Health Potion", KindHealth, 50, 25, 1),
            new ItemDefinition("ManaPotion", "Mana Potion", KindMana, 30, 20, 1),
            new ItemDefinition("Antidote", "Antidote", KindAntidote, 0, 40, 1),
            new ItemDefinition("GreaterHealthPotion", "Greater Health Potion", KindHealth, 150, 70, 3),
            new ItemDefinition("GreaterManaPotion", "Greater Mana Potion", KindMana, 90, 55, 3),
            new ItemDefinition("Elixir", "Elixir of Vigor", KindHealth, 400, 260, 5)
        };

        public static ItemDefinition Find(string key)
        {
            foreach (ItemDefinition def in All)
            {
                if (def.Key == key) return def;
            }
            return null;
        }

        public static IConsumable Create(string key)
        {
            ItemDefinition def = Find(key);
            if (def == null) return null;

            if (def.Kind == KindHealth) return new HealthPotion(def.Name, def.Amount);
            else if (def.Kind == KindMana) return new ManaPotion(def.Name, def.Amount);
            else if (def.Kind == KindAntidote) return new AntidotePotion(def.Name);
            else return null;
        }
    }
}
