using System;
using System.Collections.Generic;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.People;

namespace EM.Tests.Fixtures
{
    /// <summary>
    /// Personnes de test, toutes inventées. Une fiche d'origine Real ne sert qu'à tester les règles des personnes réelles :
    /// aucun nom, pseudo ni fait d'une vraie personne n'entre dans le dépôt public (ADR-033).
    /// </summary>
    public static class TestPeople
    {
        /// <summary>Joueur fictif complet : profil, attributs, personnalité, tempérament, un défaut.</summary>
        public static Player FictionalPlayer() => new Player
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "joueur-test",
            Origin = EntityOrigin.Fictional,
            GameModuleId = "cs",
            Identity = new PersonIdentity { Nickname = "Testeur", Aliases = { "Testeur2" }, Nationalities = { "fr" } },
            Birth = new Birth { Date = new PartialDate(2003, 4, 12) },
            Profile = Profile(),
            Details = Details(),
            Memberships =
            {
                new PlayerMembership
                {
                    OrganizationId = "club-test",
                    ValidFrom = new PartialDate(2024, 1, 15),
                    Status = MembershipStatus.Active,
                    Contract = new ContractTerms { Status = ContractStatus.Professional, MonthlySalary = 8000, Expires = new PartialDate(2026, 12) },
                },
            },
            Ratings = { Ratings(new DateTime(2024, 1, 1)) },
            Personality = new PersonalityProfile { Ambition = 15, Ego = 12, Discipline = 9, Professionalism = 11, Loyalty = 8, Sportsmanship = 7, SelfControl = 6, Provocation = 16, Sociability = 13 },
            Temperament = new TemperamentProfile { Composure = 13, Consistency = 11, BigMatch = 14 },
            Flaws = { Flaw.TiltProne },
            Provenance = TestWorld.TestProvenance(),
        };

        /// <summary>
        /// Personne réelle inventée, telle qu'une ingestion l'écrirait : faits sourcés, profil et attributs estimés, ni
        /// personnalité ni tempérament (non documentés), naissance à l'année.
        /// </summary>
        public static Player RealPlayer() => new Player
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "exemple-reel",
            Origin = EntityOrigin.Real,
            GameModuleId = "cs",
            ExternalIds = new ExternalIds { Liquipedia = "Exemple_Reel" },
            Identity = new PersonIdentity { Nickname = "Exemple", Nationalities = { "be" } },
            Birth = new Birth { Date = new PartialDate(2001) },
            Profile = new PlayerProfile
            {
                Roles = { new RoleAssignment { Role = PlayerRole.Rifler, Primary = true } },
                Provenance = Estimated("Rôle d'après la page de la source."),
            },
            Details = new PlayerDetails
            {
                Occupation = Occupation.FullTimePlayer,
                Languages = { "fr" },
                Provenance = Estimated("Langue d'après la nationalité ; occupation d'après le palier."),
            },
            Memberships =
            {
                new PlayerMembership { OrganizationName = "Ancienne équipe hors du monde", ValidFrom = new PartialDate(2019), ValidUntil = new PartialDate(2021, 3), Status = MembershipStatus.Active },
                new PlayerMembership { OrganizationId = "club-test", ValidFrom = new PartialDate(2021, 3, 2), Status = MembershipStatus.Active },
            },
            Ratings = { WithProvenance(Ratings(new DateTime(2026, 1, 1)), Estimated("Palier de l'équipe et classements publics (méthode de test).")) },
            Provenance = new Provenance { Status = ProvenanceStatus.Sourced, Sources = { "Source de test, consultée le 2026-11-30" } },
        };

        /// <summary>Joueur personnalisé d'un pack : gabarit sans équipe, un bloc d'attributs valable depuis toujours.</summary>
        public static Player CustomPlayer() => new Player
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "custom-joueur-1",
            Origin = EntityOrigin.Custom,
            GameModuleId = "cs",
            Identity = new PersonIdentity { Nickname = "MonJoueur", Nationalities = { "fr" } },
            Birth = new Birth { Date = new PartialDate(2006) },
            Profile = Profile(),
            Details = Details(),
            Ratings = { Ratings(null) },
            Personality = PersonalityProfile.Neutral(),
            Temperament = TemperamentProfile.Neutral(),
            Provenance = new Provenance { Status = ProvenanceStatus.Design, Notes = "Créé par l'utilisateur (menu F1)." },
        };

        public static StaffMember FictionalStaff() => new StaffMember
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "coach-test",
            Origin = EntityOrigin.Fictional,
            GameModuleId = "cs",
            Identity = new PersonIdentity { Nickname = "Coach Test", Nationalities = { "se" } },
            Birth = new Birth { Date = new PartialDate(1990) },
            Details = new StaffDetails { Languages = { "sv", "en" } },
            Positions = { new StaffAssignment { OrganizationId = "club-test", Position = StaffPosition.Coach, ValidFrom = new PartialDate(2023, 8) } },
            Ratings = { StaffRatings(new DateTime(2024, 1, 1)) },
            Personality = new PersonalityProfile { Ambition = 12, Ego = 8, Discipline = 15, Professionalism = 16, Loyalty = 13, Sportsmanship = 14, SelfControl = 15, Provocation = 4, Sociability = 11 },
            Provenance = TestWorld.TestProvenance(),
        };

        public static PlayerProfile Profile() => new PlayerProfile
        {
            Roles =
            {
                new RoleAssignment { Role = PlayerRole.Sniper, Primary = true },
                new RoleAssignment { Role = PlayerRole.InGameLeader, Primary = false },
            },
        };

        public static PlayerDetails Details() => new PlayerDetails
        {
            Occupation = Occupation.FullTimePlayer,
            Languages = { "fr", "en" },
        };

        public static PlayerRatings Ratings(DateTime? asOf) => new PlayerRatings
        {
            AsOf = asOf,
            Technical = new TechnicalAttributes { Aim = 15, Reflexes = 14, RecoilControl = 13, Positioning = 12, Utility = 11, GameSense = 13, Communication = 12, Awp = 16.5 },
            Mental = new MentalAttributes { Leadership = 10, Adaptability = 12 },
            Physical = new PhysicalAttributes { Stamina = 13, Longevity = 11 },
            Hidden = new HiddenAttributes { Potential = 17 },
            RoleFamiliarity = { new RoleFamiliarity { Role = PlayerRole.Sniper, Level = 15.25 } },
        };

        public static StaffRatings StaffRatings(DateTime? asOf) => new StaffRatings
        {
            AsOf = asOf,
            Tactics = 14,
            Training = 13,
            Analysis = 12,
            ManManagement = 11,
            MentalPreparation = 9,
            Physiotherapy = 3,
            JudgingAbility = 12,
            JudgingPotential = 13,
            Negotiation = 8,
        };

        public static Provenance Estimated(string method) => new Provenance { Status = ProvenanceStatus.Estimated, Notes = method };

        private static PlayerRatings WithProvenance(PlayerRatings ratings, Provenance provenance)
        {
            ratings.Provenance = provenance;
            return ratings;
        }
    }
}
