using System;
using System.Collections.Generic;
using EM.Sim.Core.Common;

namespace EM.Data
{
    /// <summary>
    /// Table de rangement de l'import (ADR-046, Data/world/import-maps/) : comment les niveaux et les régions d'une source
    /// externe se rangent dans nos circuits et nos régions. Un fichier par jeu et par source. Le rangement est un choix de
    /// jeu : provenance Design. Un niveau ou une région sans correspondance n'a pas de valeur par défaut : l'outil d'import
    /// refuse alors d'écrire.
    /// </summary>
    public sealed class ImportMap : IDataEntity
    {
        public int SchemaVersion { get; set; }
        public string Id { get; set; }
        public string GameModuleId { get; set; }

        /// <summary>Source externe de la table (identifiant en kebab-case, ex. « liquipedia »).</summary>
        public string Source { get; set; }

        /// <summary>Niveaux, dans l'ordre : la première correspondance l'emporte.</summary>
        public List<ImportTier> Tiers { get; set; } = new List<ImportTier>();

        /// <summary>Régions de la source vers nos régions.</summary>
        public List<ImportRegion> Regions { get; set; } = new List<ImportRegion>();

        public Provenance Provenance { get; set; }

        public List<string> Validate()
        {
            var errors = new List<string>();
            ValueChecks.Required(Id, "identifiant manquant", errors);
            ValueChecks.Required(GameModuleId, "jeu manquant", errors);
            ValueChecks.Required(Source, "source manquante", errors);
            if (!string.IsNullOrWhiteSpace(Source) && !DataIds.IsValid(Source)) errors.Add("source invalide (kebab-case ASCII attendu)");
            if (Tiers == null || Tiers.Count == 0) errors.Add("aucun niveau");
            else ValidateTiers(errors);
            if (Regions == null) errors.Add("régions manquantes");
            else ValidateRegions(errors);
            errors.AddRange(Provenance.ValidateRequired(Provenance));
            return errors;
        }

        private void ValidateTiers(List<string> errors)
        {
            var pairs = new HashSet<string>(StringComparer.Ordinal);
            var catchAll = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Tiers.Count; i++)
            {
                var tier = Tiers[i];
                string label = "niveau n°" + (i + 1);
                if (tier == null)
                {
                    errors.Add(label + " : entrée vide");
                    continue;
                }

                bool named = !string.IsNullOrWhiteSpace(tier.LiquipediaTier);
                if (!named) errors.Add(label + " : niveau de la source manquant");
                if (tier.PublisherTier != null && string.IsNullOrWhiteSpace(tier.PublisherTier)) errors.Add(label + " : niveau de l'éditeur vide (null ou un texte non vide)");
                if (string.IsNullOrWhiteSpace(tier.CircuitId)) errors.Add(label + " : circuit manquant");
                else if (!DataIds.IsValid(tier.CircuitId)) errors.Add(label + " : circuit invalide (kebab-case ASCII attendu)");
                if (tier.RegionId != null && !DataIds.IsValid(tier.RegionId)) errors.Add(label + " : région invalide (kebab-case ASCII attendu)");
                if (!named) continue;

                string key = tier.LiquipediaTier + "\u001f" + tier.PublisherTier;
                if (!pairs.Add(key)) errors.Add(label + " : doublon du niveau de la source et du niveau de l'éditeur");
                else if (catchAll.Contains(tier.LiquipediaTier) && tier.PublisherTier != null) errors.Add(label + " : jamais atteint, un niveau précédent prend déjà tous les niveaux de l'éditeur de ce niveau de la source");
                if (tier.PublisherTier == null) catchAll.Add(tier.LiquipediaTier);
            }
        }

        private void ValidateRegions(List<string> errors)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < Regions.Count; i++)
            {
                var region = Regions[i];
                string label = "région n°" + (i + 1);
                if (region == null)
                {
                    errors.Add(label + " : entrée vide");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(region.LiquipediaRegion)) errors.Add(label + " : région de la source manquante");
                else if (!seen.Add(region.LiquipediaRegion)) errors.Add(label + " : doublon de la région de la source");
                if (string.IsNullOrWhiteSpace(region.RegionId)) errors.Add(label + " : région du jeu manquante");
                else if (!DataIds.IsValid(region.RegionId)) errors.Add(label + " : région du jeu invalide (kebab-case ASCII attendu)");
            }
        }
    }

    /// <summary>Un niveau de la source rangé dans un circuit (et, au besoin, une région).</summary>
    public sealed class ImportTier
    {
        /// <summary>Niveau de la source, tel qu'elle l'écrit.</summary>
        public string LiquipediaTier { get; set; }

        /// <summary>Niveau de l'éditeur (ex. Major) ; null = n'importe lequel. Écrit, null compris.</summary>
        [MustBeWritten]
        public string PublisherTier { get; set; }

        public string CircuitId { get; set; }

        /// <summary>Région imposée par ce niveau ; null = celle de la table des régions. Écrite, null comprise.</summary>
        [MustBeWritten]
        public string RegionId { get; set; }
    }

    /// <summary>Une région de la source rangée dans une de nos régions.</summary>
    public sealed class ImportRegion
    {
        public string LiquipediaRegion { get; set; }
        public string RegionId { get; set; }
    }
}
