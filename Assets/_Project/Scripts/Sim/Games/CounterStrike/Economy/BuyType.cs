namespace EM.Sim.Games.CounterStrike.Economy
{
    public enum BuyType
    {
        /// <summary>Round pistol : pistolet de départ, armure ou utilitaires.</summary>
        Pistol = 0,

        /// <summary>Eco sèche : on garde l'argent pour un full buy au round suivant.</summary>
        Eco = 1,

        /// <summary>Demi-achat : pistolet amélioré et armure.</summary>
        HalfBuy = 2,

        /// <summary>Force buy : on dépense tout, même sans fusils pour tout le monde.</summary>
        ForceBuy = 3,

        /// <summary>Eco d'équipe, mais un joueur riche s'équipe seul (fusil ou AWP).</summary>
        HeroBuy = 4,

        /// <summary>Achat complet : fusil, armure, utilitaires.</summary>
        FullBuy = 5,
    }

    /// <summary>Décision quand le round est mal engagé : le jouer ou sauver son équipement.</summary>
    public enum RoundEndDecision
    {
        Play = 0,
        Save = 1,
    }
}
