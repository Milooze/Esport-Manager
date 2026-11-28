namespace EM.Sim.Core.Careers
{
    /// <summary>Les deux expériences proposées dès la création de partie.</summary>
    public enum CareerMode
    {
        /// <summary>
        /// Mode A « From Zero to Major » : structure créée de zéro, budget quasi nul, aucun sponsor, pas de gaming
        /// house, roster de joueurs à gros défauts ; il faut gravir toute la pyramide jusqu'au Major.
        /// </summary>
        FromZeroToMajor = 0,

        /// <summary>
        /// Mode B « Équipe établie » : reprise d'un club en place, avec son ADN, sa hiérarchie, ses stratégies
        /// rodées et les attentes de sa direction et de ses fans.
        /// </summary>
        EstablishedTeam = 1,
    }

    /// <summary>Façon de démarrer en mode A.</summary>
    public enum ModeAStartKind
    {
        /// <summary>Créer sa propre structure.</summary>
        NewOrganization = 0,

        /// <summary>Reprendre un petit mix amateur existant.</summary>
        TakeOverAmateurMix = 1,
    }
}
