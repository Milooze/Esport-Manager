using System;
using EM.Sim.Core.Diagnostics;
using EM.Sim.Games.CounterStrike.Match;
using EM.Sim.Games.CounterStrike.Rules;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Décision d'achat d'une équipe pour le prochain round, avec sa raison lisible.</summary>
    public sealed class BuyPlan
    {
        public BuyPlan(BuyType type, string heroPlayerId, string reason)
        {
            Type = type;
            HeroPlayerId = heroPlayerId;
            Reason = reason;
        }

        public BuyType Type { get; }

        /// <summary>Joueur qui s'équipe seul lors d'un hero buy ; null sinon.</summary>
        public string HeroPlayerId { get; }

        public string Reason { get; }
    }

    /// <summary>
    /// IGL virtuel : décision d'achat déterministe et explicable. Règles, dans l'ordre :
    /// 1. round pistol ; 2. dernier round avant la remise à zéro de l'argent : tout dépenser ;
    /// 3. assez de joueurs peuvent acheter complet : full buy ; 4. round bonus après un pistol gagné ;
    /// 5. balle de match adverse : force buy ; 6. une eco garantit le full buy suivant : eco, ou hero buy si un joueur
    /// riche peut s'équiper sans compromettre le round suivant ; 7. bonus de défaite au maximum : force buy ;
    /// 8. sinon demi-achat. Les consignes du manager pourront remplacer cette décision (phase 5).
    /// </summary>
    public static class BuyPlanner
    {
        public static BuyPlan Decide(TeamEconomy team, int teamIndex, MatchState match, CsRuleset ruleset, BuyPolicy policy, DecisionLog log = null)
        {
            if (team == null) throw new ArgumentNullException(nameof(team));
            if (match == null) throw new ArgumentNullException(nameof(match));
            if (ruleset == null) throw new ArgumentNullException(nameof(ruleset));
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (teamIndex != 0 && teamIndex != 1) throw new ArgumentOutOfRangeException(nameof(teamIndex));

            var plan = DecideCore(team, teamIndex, match, ruleset, policy);
            log?.Add("Achat", team.TeamId + " : " + plan.Type + " — " + plan.Reason);
            return plan;
        }

        private static BuyPlan DecideCore(TeamEconomy team, int teamIndex, MatchState match, CsRuleset ruleset, BuyPolicy policy)
        {
            if (match.NextIsPistolRound) return new BuyPlan(BuyType.Pistol, null, "round pistol");

            int fullCost = ruleset.KitCost(BuyType.FullBuy, team.Side);
            int canFull = CountAtLeast(team, fullCost);

            if (match.NextIsLastRoundOfHalf)
            {
                return canFull >= policy.MinPlayersForFullBuy
                    ? new BuyPlan(BuyType.FullBuy, null, "dernier round avant la remise à zéro de l'argent : on dépense tout")
                    : new BuyPlan(BuyType.ForceBuy, null, "dernier round avant la remise à zéro de l'argent : rien à économiser");
            }

            if (canFull >= policy.MinPlayersForFullBuy)
            {
                return new BuyPlan(BuyType.FullBuy, null, canFull + " joueurs peuvent s'offrir le panier complet (" + fullCost + " $)");
            }

            if (policy.BuyBonusRoundAfterPistolWin && match.PreviousWasPistolRound && match.LastRoundWinnerIndex == teamIndex)
            {
                return new BuyPlan(BuyType.ForceBuy, null, "round bonus après le pistol gagné : l'adversaire est en eco");
            }

            if (policy.ForceWhenOpponentOnMatchPoint && match.IsMatchPoint(1 - teamIndex))
            {
                return new BuyPlan(BuyType.ForceBuy, null, "balle de match adverse : aucun round à sacrifier");
            }

            int nextLossBonus = team.LossBonus.NextLossBonus;
            int maxMoney = ruleset.Economy.MaxMoney;
            int canFullAfterEco = 0;
            foreach (var wallet in team.Players)
            {
                if (Math.Min(wallet.Money + nextLossBonus, maxMoney) >= fullCost) canFullAfterEco++;
            }

            if (canFullAfterEco >= policy.MinPlayersForFullBuy)
            {
                if (policy.AllowHeroBuy && ruleset.HasKit(BuyType.HeroBuy, team.Side))
                {
                    int heroCost = ruleset.KitCost(BuyType.HeroBuy, team.Side);
                    var hero = Richest(team);
                    if (hero.Money >= heroCost && hero.Money - heroCost + nextLossBonus >= fullCost)
                    {
                        return new BuyPlan(BuyType.HeroBuy, hero.PlayerId,
                            "eco d'équipe ; " + hero.PlayerId + " s'équipe sans compromettre le full buy suivant");
                    }
                }

                return new BuyPlan(BuyType.Eco, null,
                    "eco : avec " + nextLossBonus + " $ de bonus de défaite, " + canFullAfterEco + " joueurs pourront acheter complet au round suivant");
            }

            if (policy.ForceWhenLossBonusMaxed && team.LossBonus.IsMaxed)
            {
                return new BuyPlan(BuyType.ForceBuy, null, "bonus de défaite déjà au maximum : une eco ne rapporterait rien de plus");
            }

            return new BuyPlan(BuyType.HalfBuy, null, "argent insuffisant même après une eco : demi-achat (pistolet et armure)");
        }

        private static int CountAtLeast(TeamEconomy team, int amount)
        {
            int count = 0;
            foreach (var wallet in team.Players)
            {
                if (wallet.Money >= amount) count++;
            }

            return count;
        }

        private static PlayerWallet Richest(TeamEconomy team)
        {
            PlayerWallet best = null;
            foreach (var wallet in team.Players)
            {
                if (best == null || wallet.Money > best.Money) best = wallet;
            }

            return best;
        }
    }
}
