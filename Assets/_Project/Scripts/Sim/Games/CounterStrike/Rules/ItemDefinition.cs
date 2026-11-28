namespace EM.Sim.Games.CounterStrike.Rules
{
    public enum ItemCategory
    {
        Pistol = 0,
        Smg = 1,
        Shotgun = 2,
        Rifle = 3,
        SniperRifle = 4,
        MachineGun = 5,
        Knife = 6,
        Grenade = 7,
        Taser = 8,
        Armor = 9,
        DefuseKit = 10,
    }

    /// <summary>Arme ou équipement d'une version du jeu : prix, prime d'élimination, chargeur, camp.</summary>
    public sealed class ItemDefinition
    {
        public string Id { get; set; }
        public ItemCategory Category { get; set; }
        public int Price { get; set; }

        /// <summary>Prime d'élimination propre à l'arme (ex. AWP) ; null = valeur de sa catégorie.</summary>
        public int? KillRewardOverride { get; set; }

        /// <summary>Balles par chargeur ; 0 pour l'équipement.</summary>
        public int MagazineSize { get; set; }

        /// <summary>Camp qui peut l'acheter ; null = les deux.</summary>
        public Side? BuyableBy { get; set; }

        public bool CanKill => Category != ItemCategory.Armor && Category != ItemCategory.DefuseKit;
    }
}
