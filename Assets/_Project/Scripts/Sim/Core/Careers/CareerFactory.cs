using System;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;

namespace EM.Sim.Core.Careers
{
    /// <summary>Crée l'état initial d'une carrière selon le mode choisi.</summary>
    public static class CareerFactory
    {
        /// <summary>Identifiant de la structure du joueur en mode A (une par sauvegarde).</summary>
        public const string PlayerOrganizationId = "player-org";

        /// <summary>Mode A : pas de sponsor, pas de gaming house, trésorerie quasi nulle, aucune direction au-dessus.</summary>
        public static CareerState CreateFromZero(CareerStartConfig config, ModeAProfile profile, EcosystemDefinition ecosystem)
        {
            RequireCommon(config, ecosystem);
            if (config.Mode != CareerMode.FromZeroToMajor) throw new ArgumentException("Ce départ est celui du mode From Zero to Major.", nameof(config));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var errors = profile.Validate();
            if (errors.Count > 0) throw new InvalidOperationException("Profil du mode A invalide : " + string.Join(" ; ", errors));
            if (string.IsNullOrWhiteSpace(config.OrganizationNameOrId)) throw new ArgumentException("Nom de structure manquant.", nameof(config));

            var navigator = new PyramidNavigator(ecosystem);
            navigator.Circuit(profile.EntryCircuitId);

            return new CareerState
            {
                Mode = config.Mode,
                Date = config.StartDate,
                Seed = config.Seed,
                GameModuleId = config.GameModuleId,
                Organization = new OrganizationState
                {
                    Id = PlayerOrganizationId,
                    DisplayName = config.OrganizationNameOrId,
                    Cash = profile.StartingCash,
                    MonthlyUpkeep = profile.MonthlyUpkeep,
                    HasGamingHouse = false,
                },
                CurrentCircuitId = profile.EntryCircuitId,
                TransferBudget = 0,
                Dna = null,
                Expectations = null,
                ModeAProfile = profile,
                PathToMajor = navigator.PathToMajor(profile.EntryCircuitId),
            };
        }

        /// <summary>Mode B : le club arrive avec son ADN, sa direction, ses sponsors et son budget de transferts.</summary>
        public static CareerState CreateEstablished(CareerStartConfig config, ClubProfile club, EcosystemDefinition ecosystem)
        {
            RequireCommon(config, ecosystem);
            if (config.Mode != CareerMode.EstablishedTeam) throw new ArgumentException("Ce départ est celui du mode Équipe établie.", nameof(config));
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (club.Id != config.ClubId) throw new ArgumentException("Le club fourni ne correspond pas au choix du joueur.", nameof(club));
            var errors = club.Validate();
            if (errors.Count > 0) throw new InvalidOperationException("Club invalide (" + club.Id + ") : " + string.Join(" ; ", errors));
            if (!club.IsActiveIn(config.StartDate.Year)) throw new InvalidOperationException(club.DefaultName + " n'existe pas en " + config.StartDate.Year + ".");

            var navigator = new PyramidNavigator(ecosystem);
            navigator.Circuit(club.CurrentCircuitId);

            return new CareerState
            {
                Mode = config.Mode,
                Date = config.StartDate,
                Seed = config.Seed,
                GameModuleId = config.GameModuleId,
                Organization = new OrganizationState
                {
                    Id = club.Id,
                    DisplayName = club.DefaultName,
                    Cash = club.StartingCash,
                    MonthlyUpkeep = club.MonthlyUpkeep,
                    SponsorIds = new System.Collections.Generic.List<string>(club.SponsorIds),
                    HasGamingHouse = club.HasGamingHouse,
                    Reputation = club.Reputation,
                    FanBase = club.FanBase,
                },
                CurrentCircuitId = club.CurrentCircuitId,
                TransferBudget = club.TransferBudget,
                Dna = club.Dna.Clone(),
                Expectations = club.Expectations.Clone(),
                PathToMajor = navigator.PathToMajor(club.CurrentCircuitId),
            };
        }

        private static void RequireCommon(CareerStartConfig config, EcosystemDefinition ecosystem)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (ecosystem == null) throw new ArgumentNullException(nameof(ecosystem));
            if (ecosystem.GameModuleId != config.GameModuleId) throw new InvalidOperationException("Cet écosystème appartient à un autre jeu.");
            if (!ecosystem.IsValidAt(config.StartDate)) throw new InvalidOperationException("L'écosystème " + ecosystem.Id + " ne couvre pas la date de départ.");
        }
    }
}
