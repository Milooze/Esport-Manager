using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;
using EM.Sim.Games.CounterStrike.Economy;

namespace EM.Sim.Games.CounterStrike.Rules
{
    public enum GameVersion
    {
        /// <summary>Version absente : refusée. Ne s'écrit jamais dans un fichier (ADR-034).</summary>
        Unknown = 0,

        /// <summary>Bêtas et versions 1.0 à 1.5.</summary>
        Cs1x = 1,
        Cs16 = 2,
        CsSource = 3,
        CsGo = 4,
        Cs2 = 5,
    }

    public sealed class UtilityMechanics
    {
        public bool MolotovAvailable { get; set; }

        /// <summary>Fumigènes volumétriques (CS2).</summary>
        public bool VolumetricSmokes { get; set; }

        /// <summary>Une grenade HE dissipe temporairement un fumigène.</summary>
        public bool HeClearsSmoke { get; set; }
    }

    /// <summary>Panier d'achat type d'un joueur, pour un type d'achat et un camp (ex. full buy T).</summary>
    public sealed class BuyKit
    {
        public BuyType Type { get; set; }
        public Side Side { get; set; }
        public List<string> ItemIds { get; set; } = new List<string>();
    }

    /// <summary>Règles en vigueur à partir d'une date : version du jeu ou mise à jour majeure.</summary>
    public sealed class CsRuleset : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string Label { get; set; }
        public GameVersion GameVersion { get; set; }
        public DateTime ValidFrom { get; set; }
        public EconomyRules Economy { get; set; }
        public MatchFormatRules MatchFormat { get; set; }
        public UtilityMechanics Utility { get; set; }
        public List<ItemDefinition> Items { get; set; } = new List<ItemDefinition>();
        public List<BuyKit> BuyKits { get; set; } = new List<BuyKit>();

        /// <summary>Pool de cartes officiel ; vide quand chaque organisateur fixait le sien.</summary>
        public List<string> MapPool { get; set; } = new List<string>();

        public Provenance Provenance { get; set; }

        public ItemDefinition Item(string itemId)
        {
            foreach (var item in Items)
            {
                if (item.Id == itemId) return item;
            }

            throw new KeyNotFoundException("Objet inconnu dans " + Id + " : " + itemId);
        }

        public bool HasItem(string itemId)
        {
            foreach (var item in Items)
            {
                if (item.Id == itemId) return true;
            }

            return false;
        }

        public int KillRewardFor(string weaponId)
        {
            var item = Item(weaponId);
            return item.KillRewardOverride ?? Economy.KillRewardFor(item.Category);
        }

        public bool HasKit(BuyType type, Side side)
        {
            foreach (var kit in BuyKits)
            {
                if (kit.Type == type && kit.Side == side) return true;
            }

            return false;
        }

        public BuyKit Kit(BuyType type, Side side)
        {
            foreach (var kit in BuyKits)
            {
                if (kit.Type == type && kit.Side == side) return kit;
            }

            throw new KeyNotFoundException("Panier " + type + " introuvable pour " + side + " dans " + Id);
        }

        public int KitCost(BuyType type, Side side)
        {
            int total = 0;
            foreach (var itemId in Kit(type, side).ItemIds) total += Item(itemId).Price;
            return total;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("identifiant manquant");
            if (GameVersion == GameVersion.Unknown) errors.Add("version du jeu manquante ou Unknown");
            if (Economy == null) errors.Add("barème économique manquant");
            else errors.AddRange(Economy.Validate());
            if (MatchFormat == null) errors.Add("format de match manquant");
            else errors.AddRange(MatchFormat.Validate());
            if (Utility == null) errors.Add("mécaniques d'utilitaires manquantes");

            var ids = new HashSet<string>();
            foreach (var item in Items)
            {
                if (!ids.Add(item.Id)) errors.Add("objet en double : " + item.Id);
                if (item.Price < 0) errors.Add("prix négatif : " + item.Id);
                if (item.CanKill && item.KillRewardOverride == null && Economy != null && !Economy.HasKillReward(item.Category))
                {
                    errors.Add("prime d'élimination manquante pour " + item.Id);
                }
            }

            foreach (var kit in BuyKits)
            {
                foreach (var itemId in kit.ItemIds)
                {
                    if (!ids.Contains(itemId))
                    {
                        errors.Add("panier " + kit.Type + "/" + kit.Side + " : objet inconnu " + itemId);
                        continue;
                    }

                    var item = Item(itemId);
                    if (item.BuyableBy.HasValue && item.BuyableBy.Value != kit.Side)
                    {
                        errors.Add("panier " + kit.Type + "/" + kit.Side + " : " + itemId + " est réservé à l'autre camp");
                    }
                }
            }

            foreach (Side side in Enum.GetValues(typeof(Side)))
            {
                if (!HasKit(BuyType.FullBuy, side)) errors.Add("panier full buy manquant pour " + side);
            }

            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }
    }
}
