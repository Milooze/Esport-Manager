namespace EM.Sim.Core.People
{
    /// <summary>Ce que fait le joueur à côté de l'équipe : limite son temps de scrim.</summary>
    public enum Occupation
    {
        FullTimePlayer = 0,
        Student = 1,
        PartTimeJob = 2,
        FullTimeJob = 3,
    }

    /// <summary>Statut contractuel : sans contrat pro, un joueur peut être débauché sans indemnité.</summary>
    public enum ContractStatus
    {
        None = 0,
        Amateur = 1,
        SemiPro = 2,
        Professional = 3,
    }

    /// <summary>Défauts marqués des recrues de départ du mode From Zero to Major.</summary>
    public enum Flaw
    {
        /// <summary>Tilte facilement après un round raté.</summary>
        TiltProne = 0,

        /// <summary>Visée irrégulière d'un match à l'autre.</summary>
        InconsistentAim = 1,

        /// <summary>Manque de discipline (consignes, horaires, utilitaires).</summary>
        Undisciplined = 2,

        /// <summary>Conflits d'ego avec les coéquipiers.</summary>
        EgoClashes = 3,
    }
}
