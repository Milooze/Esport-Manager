using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Sim.Games.CounterStrike.Economy
{
    /// <summary>Profil d'achat d'un IGL (données, Data/eras/buy-policies) : seuils et prise de risque.</summary>
    public sealed class BuyPolicy : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }

        /// <summary>Nombre de joueurs qui doivent pouvoir s'offrir le panier complet pour lancer un full buy.</summary>
        public int MinPlayersForFullBuy { get; set; }

        public bool AllowHeroBuy { get; set; }

        /// <summary>Acheter le round qui suit un pistol gagné (l'adversaire est en eco).</summary>
        public bool BuyBonusRoundAfterPistolWin { get; set; }

        public bool ForceWhenOpponentOnMatchPoint { get; set; }

        /// <summary>Forcer quand le bonus de défaite est au maximum : une eco ne rapporterait rien de plus.</summary>
        public bool ForceWhenLossBonusMaxed { get; set; }

        /// <summary>En dessous de cette chance de gagner le round, on envisage de sauver l'équipement.</summary>
        public double SaveBelowWinChance { get; set; }

        /// <summary>Valeur nette minimale de l'équipement pour qu'un save vaille la peine.</summary>
        public int MinEquipmentValueToSave { get; set; }

        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("identifiant manquant");

            // Écrit ainsi pour refuser aussi NaN, qu'aucune comparaison ne situe dans l'intervalle.
            if (!(SaveBelowWinChance >= 0 && SaveBelowWinChance <= 1)) errors.Add("seuil de save hors de [0, 1]");
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }
}
