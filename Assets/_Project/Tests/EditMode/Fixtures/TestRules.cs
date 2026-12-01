using System;
using System.Collections.Generic;
using EM.Data.Json;
using EM.Sim.Games.CounterStrike;
using EM.Sim.Games.CounterStrike.Economy;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Tests.Fixtures
{
    /// <summary>Règles de test : valeurs choisies pour les tests, pas des affirmations historiques.</summary>
    public static class TestRules
    {
        public static EconomyRules Economy(LossBonusAfterWin afterWin = LossBonusAfterWin.Reset, int startingLossCount = 0)
        {
            return new EconomyRules
            {
                StartMoney = 800,
                MaxMoney = 16000,
                LossBonusLadder = new List<int> { 1400, 1900, 2400, 2900, 3400 },
                LossBonusAfterWin = afterWin,
                StartingLossCount = startingLossCount,
                WinRewards = new List<WinReward>
                {
                    new WinReward { Condition = RoundWinCondition.Elimination, Amount = 3250 },
                    new WinReward { Condition = RoundWinCondition.BombDetonated, Amount = 3500 },
                    new WinReward { Condition = RoundWinCondition.BombDefused, Amount = 3500 },
                    new WinReward { Condition = RoundWinCondition.TimeExpired, Amount = 3250 },
                },
                PlantBonusOnLoss = 800,
                PlanterReward = 300,
                DefuserReward = 300,
                NoLossBonusForTSurvivorsOnTimeExpiry = true,
                KillRewards = new List<CategoryKillReward>
                {
                    new CategoryKillReward { Category = ItemCategory.Pistol, Amount = 300 },
                    new CategoryKillReward { Category = ItemCategory.Smg, Amount = 600 },
                    new CategoryKillReward { Category = ItemCategory.Shotgun, Amount = 900 },
                    new CategoryKillReward { Category = ItemCategory.Rifle, Amount = 300 },
                    new CategoryKillReward { Category = ItemCategory.SniperRifle, Amount = 300 },
                    new CategoryKillReward { Category = ItemCategory.MachineGun, Amount = 300 },
                    new CategoryKillReward { Category = ItemCategory.Knife, Amount = 1500 },
                    new CategoryKillReward { Category = ItemCategory.Grenade, Amount = 300 },
                    new CategoryKillReward { Category = ItemCategory.Taser, Amount = 0 },
                },
                OvertimeStartMoney = 10000,
            };
        }

        public static CsRuleset Ruleset(int roundsPerHalf = 15, LossBonusAfterWin afterWin = LossBonusAfterWin.Reset, int startingLossCount = 0)
        {
            return new CsRuleset
            {
                SchemaVersion = DataSchema.CurrentVersion,
                Id = "test-ruleset",
                Label = "Règles de test",
                GameVersion = GameVersion.CsGo,
                ValidFrom = new DateTime(2012, 8, 21),
                Economy = Economy(afterWin, startingLossCount),
                MatchFormat = new MatchFormatRules { RoundsPerHalf = roundsPerHalf, OvertimeEnabled = true, OvertimeRoundsPerHalf = 3 },
                Utility = new UtilityMechanics { MolotovAvailable = true },
                Items = new List<ItemDefinition>
                {
                    Item("glock", ItemCategory.Pistol, 200, Side.Terrorists),
                    Item("usp", ItemCategory.Pistol, 200, Side.CounterTerrorists),
                    Item("p250", ItemCategory.Pistol, 300, null),
                    Item("mac10", ItemCategory.Smg, 1050, Side.Terrorists),
                    Item("mp9", ItemCategory.Smg, 1250, Side.CounterTerrorists),
                    Item("ak47", ItemCategory.Rifle, 2700, Side.Terrorists),
                    Item("m4a4", ItemCategory.Rifle, 3100, Side.CounterTerrorists),
                    new ItemDefinition { Id = "awp", Category = ItemCategory.SniperRifle, Price = 4750, KillRewardOverride = 100, MagazineSize = 10 },
                    Item("knife", ItemCategory.Knife, 0, null),
                    Item("he", ItemCategory.Grenade, 300, null),
                    Item("smoke", ItemCategory.Grenade, 300, null),
                    Item("flash", ItemCategory.Grenade, 200, null),
                    Item("kevlar", ItemCategory.Armor, 650, null),
                    Item("vesthelm", ItemCategory.Armor, 1000, null),
                    Item("defuser", ItemCategory.DefuseKit, 400, Side.CounterTerrorists),
                },
                BuyKits = new List<BuyKit>
                {
                    Kit(BuyType.Pistol, Side.Terrorists, "kevlar"),
                    Kit(BuyType.Pistol, Side.CounterTerrorists, "kevlar"),
                    Kit(BuyType.Eco, Side.Terrorists),
                    Kit(BuyType.Eco, Side.CounterTerrorists),
                    Kit(BuyType.HalfBuy, Side.Terrorists, "p250", "kevlar"),
                    Kit(BuyType.HalfBuy, Side.CounterTerrorists, "p250", "kevlar"),
                    Kit(BuyType.ForceBuy, Side.Terrorists, "mac10", "kevlar", "flash"),
                    Kit(BuyType.ForceBuy, Side.CounterTerrorists, "mp9", "kevlar", "flash"),
                    Kit(BuyType.HeroBuy, Side.Terrorists, "awp", "kevlar"),
                    Kit(BuyType.HeroBuy, Side.CounterTerrorists, "awp", "kevlar"),
                    Kit(BuyType.FullBuy, Side.Terrorists, "ak47", "vesthelm", "smoke", "flash", "he"),
                    Kit(BuyType.FullBuy, Side.CounterTerrorists, "m4a4", "vesthelm", "defuser", "smoke", "flash"),
                },
                Provenance = TestWorld.TestProvenance(),
            };
        }

        public static BuyPolicy Policy() => new BuyPolicy
        {
            SchemaVersion = DataSchema.CurrentVersion,
            Id = "test-policy",
            MinPlayersForFullBuy = 4,
            AllowHeroBuy = true,
            BuyBonusRoundAfterPistolWin = true,
            ForceWhenOpponentOnMatchPoint = true,
            ForceWhenLossBonusMaxed = true,
            SaveBelowWinChance = 0.15,
            MinEquipmentValueToSave = 2500,
            Provenance = TestWorld.TestProvenance(),
        };

        public static TeamEconomy Team(string id, Side side, EconomyRules rules) =>
            new TeamEconomy(id, side, new[] { id + "1", id + "2", id + "3", id + "4", id + "5" }, rules);

        private static ItemDefinition Item(string id, ItemCategory category, int price, Side? side) =>
            new ItemDefinition { Id = id, Category = category, Price = price, BuyableBy = side };

        private static BuyKit Kit(BuyType type, Side side, params string[] items) =>
            new BuyKit { Type = type, Side = side, ItemIds = new List<string>(items) };
    }
}
