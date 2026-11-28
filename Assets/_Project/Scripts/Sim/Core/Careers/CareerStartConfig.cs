using System;

namespace EM.Sim.Core.Careers
{
    /// <summary>Choix du joueur à la création de partie.</summary>
    public sealed class CareerStartConfig
    {
        public CareerMode Mode { get; set; }
        public DateTime StartDate { get; set; }

        /// <summary>Graine de la sauvegarde : toute la partie en découle (déterminisme).</summary>
        public ulong Seed { get; set; }

        public string GameModuleId { get; set; }
        public string RegionId { get; set; }

        /// <summary>Mode A uniquement.</summary>
        public ModeAStartKind ModeAStart { get; set; }

        /// <summary>Mode A : nom de la structure créée, ou identifiant du mix amateur repris.</summary>
        public string OrganizationNameOrId { get; set; }

        /// <summary>Mode B uniquement : identifiant du club repris.</summary>
        public string ClubId { get; set; }
    }
}
