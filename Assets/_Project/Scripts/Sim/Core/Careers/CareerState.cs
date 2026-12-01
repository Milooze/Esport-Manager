using System;
using System.Collections.Generic;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.Teams;

namespace EM.Sim.Core.Careers
{
    /// <summary>État d'une carrière en cours (racine de la sauvegarde côté simulation).</summary>
    public sealed class CareerState
    {
        public CareerMode Mode { get; set; }
        public DateTime Date { get; set; }
        public ulong Seed { get; set; }
        public string GameModuleId { get; set; }
        public OrganizationState Organization { get; set; }
        public string CurrentCircuitId { get; set; }

        /// <summary>Budget de transferts disponible (0 en mode A au départ).</summary>
        public long TransferBudget { get; set; }

        /// <summary>ADN de l'équipe : hérité du club en mode B, à construire match après match en mode A.</summary>
        public TeamDna Dna { get; set; }

        /// <summary>Climat du vestiaire : celui du club au départ en mode B (neutre s'il n'est pas documenté), null en mode A.</summary>
        public TeamClimate Climate { get; set; }

        /// <summary>Attentes de la direction ; null en mode A, où le manager est sa propre direction.</summary>
        public BoardExpectations Expectations { get; set; }

        /// <summary>Paramètres de génération du roster de départ et des contraintes du mode A.</summary>
        public ModeAProfile ModeAProfile { get; set; }

        /// <summary>Objectif affiché : chemin le plus court jusqu'au Major depuis le circuit actuel.</summary>
        public IReadOnlyList<string> PathToMajor { get; set; }
    }
}
