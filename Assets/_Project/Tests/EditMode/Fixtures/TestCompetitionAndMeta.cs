using System;
using EM.Data.Json;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Teams;
using EM.Sim.Games.CounterStrike.Meta;

namespace EM.Tests.Fixtures
{
    /// <summary>Tournoi et technologie de test, fictifs.</summary>
    public static class TestCompetitionAndMeta
    {
        /// <summary>Tournoi fictif terminé : phase suisse puis playoffs, deux équipes du monde et une hors du monde.</summary>
        public static Tournament Tournament() => new Tournament
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "tournoi-test",
            Origin = EntityOrigin.Fictional,
            GameModuleId = "cs",
            DefaultName = "Coupe de test",
            CircuitId = "tier2",
            SeriesId = "serie-test",
            RegionId = null,
            Venue = Venue.Hybrid,
            StartDate = new DateTime(2025, 3, 1),
            EndDate = new DateTime(2025, 3, 9),
            PrizePool = 250000,
            Payouts =
            {
                new Payout { PlaceFrom = 1, PlaceTo = 1, Prize = 100000, RankingPoints = 1000 },
                new Payout { PlaceFrom = 2, PlaceTo = 2, Prize = 50000, RankingPoints = 700 },
                new Payout { PlaceFrom = 3, PlaceTo = 4, Prize = 25000, RankingPoints = null },
            },
            MapPool = { "map-a", "map-b" },
            Stages =
            {
                new TournamentStage
                {
                    Id = "suisse", DefaultName = "Phase suisse", Format = StageFormat.Swiss, BestOf = 1, DecidersBestOf = 3,
                    TeamCount = 16, AdvancingCount = 8, StartDate = new DateTime(2025, 3, 1), EndDate = new DateTime(2025, 3, 4),
                },
                new TournamentStage
                {
                    Id = "playoffs", DefaultName = "Playoffs", Format = StageFormat.SingleElimination, BestOf = 3, FinalBestOf = 5,
                    TeamCount = 8, AdvancingCount = 0, StartDate = new DateTime(2025, 3, 6), EndDate = new DateTime(2025, 3, 9),
                },
            },
            Participants =
            {
                new TournamentParticipant { OrganizationId = "club-test", Entry = EntryKind.Invitation, Seed = 1 },
                new TournamentParticipant { OrganizationId = "club-deux", Entry = EntryKind.Qualifier, StartStageId = "suisse" },
                new TournamentParticipant { OrganizationName = "Équipe d'une autre région", Entry = EntryKind.Ranking },
            },
            Results =
            {
                new TournamentResult { OrganizationId = "club-test", PlaceFrom = 1, PlaceTo = 1 },
                new TournamentResult { OrganizationName = "Équipe d'une autre région", PlaceFrom = 3, PlaceTo = 4 },
            },
            Provenance = TestWorld.TestProvenance(),
        };

        public static TacticalTechnology Technology() => new TacticalTechnology
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "tech-test",
            DefaultName = "Exécution de test",
            Category = TechnologyCategory.Utility,
            Prerequisites = { "tech-base" },
            IntroducedOn = new PartialDate(2014),
            YearlyDiscoveryChance = 0.1,
            RequiredMechanics = { RequiredMechanic.MolotovAvailable },
            Adoption = new AdoptionProfile { WeeksToLearn = 6, PlaystyleAffinity = { Playstyle.Structured } },
            Provenance = TestWorld.TestProvenance(),
        };
    }
}
