using System;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.Teams;

namespace EM.Sim.Core.Careers
{
    /// <summary>Crée l'état initial d'une carrière selon le mode choisi.</summary>
    public static class CareerFactory
    {
        /// <summary>
        /// Identifiant de la structure fondée en mode A (une par sauvegarde), au préfixe des entités personnalisées. L'export
        /// vers le pack personnel lui donnera un numéro libre (phase 7).
        /// </summary>
        public const string PlayerOrganizationId = "custom-org";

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

        /// <summary>
        /// Mode B : le club arrive avec son ADN, sa direction, ses sponsors et son budget de transferts, tels que les décrit
        /// son instantané en vigueur à la date de départ. Sans climat dans l'instantané, c'est defaultClimate, fourni par
        /// l'appelant (il viendra d'un fichier de règles de Data/, BACKLOG P1 n°14), qui prend sa place. Le club peut être fictif, réel (pack) ou personnalisé.
        /// </summary>
        public static CareerState CreateEstablished(CareerStartConfig config, Organization club, EcosystemDefinition ecosystem, TeamClimate defaultClimate)
        {
            RequireCommon(config, ecosystem);
            if (config.Mode != CareerMode.EstablishedTeam) throw new ArgumentException("Ce départ est celui du mode Équipe établie.", nameof(config));
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (defaultClimate == null) throw new ArgumentNullException(nameof(defaultClimate));
            var climateErrors = defaultClimate.Validate();
            if (climateErrors.Count > 0) throw new InvalidOperationException("Climat par défaut invalide : " + string.Join(" ; ", climateErrors));
            if (club.Id != config.ClubId) throw new ArgumentException("Le club fourni ne correspond pas au choix du joueur.", nameof(club));
            var errors = club.Validate();
            if (errors.Count > 0) throw new InvalidOperationException("Club invalide (" + club.Id + ") : " + string.Join(" ; ", errors));
            if (club.GameModuleId != config.GameModuleId) throw new InvalidOperationException("Ce club appartient à un autre jeu.");
            string name = club.NameAt(config.StartDate);
            if (!club.IsActiveAt(config.StartDate)) throw new InvalidOperationException(name + " n'existe pas le " + Day(config.StartDate) + ".");

            // L'état d'un club sans instantané se déduira des paramètres du monde (phase 5) ; d'ici là, le mode B l'exige.
            var state = club.SnapshotAt(config.StartDate);
            if (state == null) throw new InvalidOperationException(name + " n'a aucun état connu au " + Day(config.StartDate) + ".");
            if (state.Expectations == null) throw new InvalidOperationException(name + " n'a pas d'attentes de direction au " + Day(config.StartDate) + ".");

            var navigator = new PyramidNavigator(ecosystem);
            navigator.Circuit(state.CircuitId);

            return new CareerState
            {
                Mode = config.Mode,
                Date = config.StartDate,
                Seed = config.Seed,
                GameModuleId = config.GameModuleId,
                Organization = new OrganizationState
                {
                    Id = club.Id,
                    DisplayName = name,
                    Cash = state.Cash,
                    MonthlyUpkeep = state.MonthlyUpkeep,
                    SponsorIds = new System.Collections.Generic.List<string>(state.SponsorIds),
                    HasGamingHouse = state.HasGamingHouse,
                    Reputation = state.Reputation,
                    FanBase = state.FanBase,
                },
                CurrentCircuitId = state.CircuitId,
                TransferBudget = state.TransferBudget,
                Dna = state.Dna.Clone(),
                Climate = (state.Climate ?? defaultClimate).Clone(),
                Expectations = state.Expectations.Clone(),
                PathToMajor = navigator.PathToMajor(state.CircuitId),
            };
        }

        private static string Day(DateTime date) => DatedPeriods.Day(date);

        private static void RequireCommon(CareerStartConfig config, EcosystemDefinition ecosystem)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (ecosystem == null) throw new ArgumentNullException(nameof(ecosystem));
            if (ecosystem.GameModuleId != config.GameModuleId) throw new InvalidOperationException("Cet écosystème appartient à un autre jeu.");
            if (!ecosystem.IsValidAt(config.StartDate)) throw new InvalidOperationException("L'écosystème " + ecosystem.Id + " ne couvre pas la date de départ.");
        }
    }
}
