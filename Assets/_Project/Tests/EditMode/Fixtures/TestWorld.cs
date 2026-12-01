using System;
using EM.Data.Json;
using EM.Sim.Core.Careers;
using EM.Sim.Core.Common;
using EM.Sim.Core.Competition;
using EM.Sim.Core.Organizations;
using EM.Sim.Core.People;
using EM.Sim.Core.Teams;
using EM.Sim.Core.World;

namespace EM.Tests.Fixtures
{
    /// <summary>Monde de test : petite pyramide, profil de mode A et club établi fictifs.</summary>
    public static class TestWorld
    {
        public static EcosystemDefinition Ecosystem() => new EcosystemDefinition
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "test-eco",
            GameModuleId = "cs",
            ValidFrom = new DateTime(2020, 1, 1),
            RegionIds = { "europe" },
            Tiers =
            {
                new TierDefinition { Id = "t0", Rank = 0, DefaultName = "Base" },
                new TierDefinition { Id = "t1", Rank = 1, DefaultName = "Ligue" },
                new TierDefinition { Id = "t2", Rank = 2, DefaultName = "Tier 2" },
                new TierDefinition { Id = "t3", Rank = 3, DefaultName = "Major" },
            },
            Circuits =
            {
                new CircuitDefinition { Id = "ladder", TierId = "t0", Format = CircuitFormat.Ladder, IsOnline = true },
                new CircuitDefinition { Id = "league", TierId = "t1", Format = CircuitFormat.LeagueSeason, IsOnline = true },
                new CircuitDefinition { Id = "tier2", TierId = "t2", Format = CircuitFormat.Event, AwardsRankingPoints = true },
                new CircuitDefinition { Id = "major", TierId = "t3", Format = CircuitFormat.Event, IsMajor = true },
            },
            Links =
            {
                new ProgressionLink { FromCircuitId = "ladder", ToCircuitId = "league", Rule = ProgressionRule.OpenRegistration },
                new ProgressionLink { FromCircuitId = "league", ToCircuitId = "tier2", Rule = ProgressionRule.TopFinishers, Value = 2 },
                new ProgressionLink { FromCircuitId = "ladder", ToCircuitId = "tier2", Rule = ProgressionRule.OpenRegistration },
                new ProgressionLink { FromCircuitId = "tier2", ToCircuitId = "major", Rule = ProgressionRule.RankingPosition, Value = 16 },
            },
            Provenance = TestProvenance(),
        };

        /// <summary>Provenance des fixtures : des valeurs de test, pas des affirmations historiques.</summary>
        public static Provenance TestProvenance() => new Provenance { Status = ProvenanceStatus.Design, Notes = "Valeurs de test." };

        public static PoachingRules Poaching() => new PoachingRules
        {
            BaseMonthlyChance = 0.05,
            NoContractMultiplier = 1.0,
            AmateurContractMultiplier = 0.6,
            SemiProContractMultiplier = 0.3,
            ProContractMultiplier = 0.05,
            VisibilityWeight = 2.0,
            MaxMonthlyChance = 0.4,
        };

        public static ModeAProfile ModeA() => new ModeAProfile
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "test-mode-a",
            StartingCash = 1500,
            MonthlyUpkeep = 150,
            EntryCircuitId = "ladder",
            RosterSize = 5,
            RosterSkillMin = 6,
            RosterSkillMax = 11,
            FlawChances = { new FlawChance { Flaw = Flaw.TiltProne, Chance = 0.5 } },
            Occupations =
            {
                new OccupationShare { Occupation = Occupation.Student, Share = 0.6 },
                new OccupationShare { Occupation = Occupation.PartTimeJob, Share = 0.4 },
            },
            Availability = new AvailabilityRules
            {
                WeeklyScrimHours =
                {
                    new OccupationHours { Occupation = Occupation.FullTimePlayer, Hours = 40 },
                    new OccupationHours { Occupation = Occupation.Student, Hours = 14 },
                    new OccupationHours { Occupation = Occupation.PartTimeJob, Hours = 12 },
                    new OccupationHours { Occupation = Occupation.FullTimeJob, Hours = 6 },
                },
            },
            Poaching = Poaching(),
            Provenance = TestProvenance(),
        };

        /// <summary>Club fictif établi, actif depuis 2015, avec un état connu au 2015-01-01.</summary>
        public static Organization Organization() => new Organization
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "club-test",
            Origin = EntityOrigin.Fictional,
            GameModuleId = "cs",
            DefaultName = "Club de test",
            RegionId = "europe",
            FoundedOn = new PartialDate(2015),
            Snapshots = { Snapshot(new DateTime(2015, 1, 1)) },
            Provenance = TestProvenance(),
        };

        public static OrganizationSnapshot Snapshot(DateTime asOf) => new OrganizationSnapshot
        {
            AsOf = asOf,
            CircuitId = "tier2",
            Cash = 2000000,
            MonthlyUpkeep = 150000,
            TransferBudget = 500000,
            SponsorIds = { "sponsor-a" },
            HasGamingHouse = true,
            Reputation = 0.8,
            FanBase = 500000,
            Dna = new TeamDna
            {
                Playstyle = Playstyle.Structured,
                IglAuthority = IglAuthority.Dictatorial,
                Hierarchy = HierarchyType.IglCentric,
                SystemRigidity = 0.8,
            },
            Climate = new TeamClimate
            {
                Cohesion = 0.75,
                Morale = 0.7,
                EgoTension = 0.2,
                MapBooks = { new MapBook { MapId = "map-a", Maturity = 0.9 } },
            },
            Expectations = new BoardExpectations { MinimumTierRank = 2, Patience = 0.5, FanPressure = 0.7 },
        };

        /// <summary>Climat par défaut fourni par l'appelant d'un départ en mode B (valeurs de test, sans crise ni livre).</summary>
        public static TeamClimate DefaultClimate() => new TeamClimate { Cohesion = 0.5, Morale = 0.5, EgoTension = 0.5 };

        /// <summary>Paramètres d'une année fictive, cohérents avec la petite pyramide de test.</summary>
        public static WorldParams WorldParams() => new WorldParams
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "world-test-2026",
            GameModuleId = "cs",
            Year = 2026,
            SkillFrontier = new SkillFrontier { Average = 11.5, Ceiling = 18 },
            TacticalSophistication = 0.8,
            Regions =
            {
                new RegionParams
                {
                    RegionId = "europe",
                    Tiers =
                    {
                        new TierParams { TierId = "t2", TeamCount = 24, AverageLevel = 13, MedianMonthlySalary = 5000, AnnualPrizeMoney = 2000000, AverageStaffSize = 2 },
                        new TierParams { TierId = "t3", TeamCount = 8, AverageLevel = 16, MedianMonthlySalary = 20000, AnnualPrizeMoney = 10000000, AverageStaffSize = 4 },
                    },
                },
            },
            SponsorMarket = 100000000,
            Provenance = TestProvenance(),
        };

        public static CareerStartConfig Config(CareerMode mode) => new CareerStartConfig
        {
            Mode = mode,
            StartDate = new DateTime(2024, 1, 1),
            Seed = 42,
            GameModuleId = "cs",
            RegionId = "europe",
            ModeAStart = ModeAStartKind.NewOrganization,
            OrganizationNameOrId = "Les Bras Cassés",
            ClubId = "club-test",
        };
    }
}
