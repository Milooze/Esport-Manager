namespace EM.Sim.Core.People
{
    /// <summary>Ce que fait le joueur à côté de l'équipe : limite son temps de scrim.</summary>
    public enum Occupation
    {
        /// <summary>Occupation absente : refusée. Ne s'écrit jamais dans un fichier (ADR-034).</summary>
        Unknown = 0,

        FullTimePlayer = 1,
        Student = 2,
        PartTimeJob = 3,
        FullTimeJob = 4,
    }

    /// <summary>Statut contractuel : sans contrat pro, un joueur peut être débauché sans indemnité.</summary>
    public enum ContractStatus
    {
        None = 0,
        Amateur = 1,
        SemiPro = 2,
        Professional = 3,
    }

    /// <summary>Défauts marqués des recrues générées (mode From Zero to Major) et des joueurs personnalisés.</summary>
    public enum Flaw
    {
        /// <summary>Défaut absent : refusé. Ne s'écrit jamais dans un fichier (ADR-034).</summary>
        Unknown = 0,

        /// <summary>Tilte facilement après un round raté.</summary>
        TiltProne = 1,

        /// <summary>Visée irrégulière d'un match à l'autre.</summary>
        InconsistentAim = 2,

        /// <summary>Manque de discipline (consignes, horaires, utilitaires).</summary>
        Undisciplined = 3,

        /// <summary>Conflits d'ego avec les coéquipiers.</summary>
        EgoClashes = 4,
    }
}
