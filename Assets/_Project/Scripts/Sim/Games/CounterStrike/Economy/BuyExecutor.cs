using System.Collections.Generic;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    public readonly struct PlayerPurchase
    {
        public PlayerPurchase(string playerId, BuyType kit, int spent)
        {
            PlayerId = playerId;
            Kit = kit;
            Spent = spent;
        }

        public string PlayerId { get; }
        public BuyType Kit { get; }
        public int Spent { get; }
    }

    /// <summary>
    /// Exécute un plan d'achat : chaque joueur prend le panier prévu, ou à défaut le meilleur panier qu'il peut
    /// s'offrir (repli : full → force → demi → eco). Lors d'un hero buy, seul le hero s'équipe.
    /// </summary>
    public static class BuyExecutor
    {
        private static readonly BuyType[] FallbackOrder = { BuyType.FullBuy, BuyType.ForceBuy, BuyType.HalfBuy, BuyType.Eco };

        public static IReadOnlyList<PlayerPurchase> Execute(BuyPlan plan, TeamEconomy team, CsRuleset ruleset)
        {
            var purchases = new List<PlayerPurchase>();
            foreach (var wallet in team.Players)
            {
                BuyType wanted = plan.Type;
                if (plan.Type == BuyType.HeroBuy) wanted = wallet.PlayerId == plan.HeroPlayerId ? BuyType.HeroBuy : BuyType.Eco;
                purchases.Add(BuyBest(wallet, wanted, team.Side, ruleset));
            }

            return purchases;
        }

        private static PlayerPurchase BuyBest(PlayerWallet wallet, BuyType wanted, Side side, CsRuleset ruleset)
        {
            foreach (var candidate in Candidates(wanted))
            {
                if (!ruleset.HasKit(candidate, side)) continue;
                int cost = ruleset.KitCost(candidate, side);
                if (wallet.TrySpend(cost)) return new PlayerPurchase(wallet.PlayerId, candidate, cost);
            }

            return new PlayerPurchase(wallet.PlayerId, BuyType.Eco, 0);
        }

        private static IEnumerable<BuyType> Candidates(BuyType wanted)
        {
            yield return wanted;
            int start;
            switch (wanted)
            {
                case BuyType.HeroBuy: start = 0; break;
                case BuyType.FullBuy: start = 1; break;
                case BuyType.ForceBuy: start = 2; break;
                case BuyType.HalfBuy: start = 3; break;
                default: yield break;
            }

            for (int i = start; i < FallbackOrder.Length; i++) yield return FallbackOrder[i];
        }
    }
}
